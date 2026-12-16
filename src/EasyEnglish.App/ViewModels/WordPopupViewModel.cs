using System.Collections.ObjectModel;
using System.Text.Json;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Dictionary;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.App.ViewModels;

public sealed record DictionaryPartRow(string PartOfSpeech, string Senses);

// Word or phrase popup: the offline dictionary answers at once; the AI is called only when the user asks.
public sealed partial class WordPopupViewModel(
    DictionaryService dictionary,
    AnalysisService analysis,
    NotebookService notebook,
    SpeechService speech,
    SettingsStore settings) : ObservableObject
{
    private const int MaxSensesPerPart = 4;

    private readonly SaveSlot saveSlot = new(notebook);
    private PopupRequest? request;
    private DictionaryEntry? entry;
    private WordInContext? aiResult;
    private ExplanationDepth depth = ExplanationDepth.Standard;

    public event EventHandler? ContentChanged;

    public ObservableCollection<DictionaryPartRow> Parts { get; } = [];

    // Meanings of each word when a selected phrase is not in the dictionary as a whole.
    public ObservableCollection<DictionaryWord> PhraseWords { get; } = [];

    public string ClipboardText => MeaningInContext.Length > 0 ? MeaningInContext : entry?.FirstSense ?? string.Empty;

    [ObservableProperty]
    public partial string Selected { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Lemma { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PartOfSpeech { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string IpaUs { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string IpaUk { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MeaningInContext { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SentenceTranslation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ContextSentence { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MemoryHook { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SelectedFormNote { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Footnote { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NotFoundMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ExistingNotice { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SaveStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    public partial bool IsAskingAi { get; set; }

    [ObservableProperty]
    public partial bool HasDictionaryResult { get; set; }

    [ObservableProperty]
    public partial bool HasAiResult { get; set; }

    [ObservableProperty]
    public partial bool SaveItem { get; set; }

    [ObservableProperty]
    public partial bool SaveContext { get; set; } = true;

    public bool CanSave => HasDictionaryResult || HasAiResult;

    public bool CanAskAi => !IsAskingAi && !HasAiResult;

    public async Task LoadAsync(PopupRequest popupRequest)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        request = popupRequest;
        depth = ExplanationDepth.Standard;
        entry = null;
        aiResult = null;
        Selected = popupRequest.Text;
        Lemma = popupRequest.Text;
        PartOfSpeech = IpaUs = IpaUk = SelectedFormNote = string.Empty;
        MeaningInContext = SentenceTranslation = MemoryHook = Footnote = string.Empty;
        ErrorMessage = NotFoundMessage = ExistingNotice = SaveStatus = string.Empty;
        HasDictionaryResult = HasAiResult = false;
        Parts.Clear();
        PhraseWords.Clear();
        ContextSentence = popupRequest.Context ?? string.Empty;
        SaveItem = false;

        await LookUpAsync();
        if (popupRequest.AutoSave && CanSave)
        {
            SaveItem = true;
        }

        if (settings.Current.AutoPronounce)
        {
            await speech.SpeakAsync(Lemma, settings.Current.DefaultAccent);
        }
    }

    [RelayCommand]
    private Task AskAiAsync() => AnalyzeAsync();

    [RelayCommand]
    private Task SimplerAsync() => ReanalyzeAsync(ExplanationDepth.Simpler);

    [RelayCommand]
    private Task MoreDetailAsync() => ReanalyzeAsync(ExplanationDepth.MoreDetail);

    [RelayCommand]
    private Task RetryAsync() => AnalyzeAsync();

    [RelayCommand]
    private Task SpeakAmericanAsync() => SpeakAsync(Accent.American);

    [RelayCommand]
    private Task SpeakBritishAsync() => SpeakAsync(Accent.British);

    partial void OnSaveItemChanged(bool value) => _ = ApplySaveAsync(value);

    partial void OnSaveContextChanged(bool value)
    {
        if (SaveItem)
        {
            _ = ResaveAsync();
        }
    }

    partial void OnHasDictionaryResultChanged(bool value) => OnPropertyChanged(nameof(CanSave));

    partial void OnHasAiResultChanged(bool value)
    {
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanAskAi));
    }

    partial void OnIsAskingAiChanged(bool value) => OnPropertyChanged(nameof(CanAskAi));

    private async Task LookUpAsync()
    {
        if (request is null)
        {
            return;
        }

        IsLookingUp = true;
        ContentChanged?.Invoke(this, EventArgs.Empty);
        entry = await dictionary.LookupAsync(request.Text);
        IReadOnlyList<DictionaryWord> words = entry is null && request.Text.Contains(' ', StringComparison.Ordinal)
            ? await dictionary.LookupWordsAsync(request.Text)
            : [];
        IsLookingUp = false;

        if (entry is null)
        {
            foreach (DictionaryWord word in words)
            {
                PhraseWords.Add(word);
            }

            NotFoundMessage = Texts.Get(!dictionary.IsAvailable ? "DictionaryMissing" : words.Count > 0 ? "PhraseNotInDictionary" : "NotInDictionary");
            ContentChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        Lemma = entry.Headword;
        PartOfSpeech = string.Join(" · ", entry.Parts.Select(p => p.PartOfSpeech.ToLowerInvariant()));
        IpaUs = entry.IpaUs ?? string.Empty;
        IpaUk = entry.IpaUk ?? string.Empty;
        foreach (DictionaryPart part in entry.Parts)
        {
            IEnumerable<string> senses = part.Senses.Take(MaxSensesPerPart).Select((sense, index) => $"{index + 1}. {sense}");
            Parts.Add(new DictionaryPartRow(part.PartOfSpeech, string.Join(Environment.NewLine, senses)));
        }

        SelectedFormNote = FormNote(entry.Headword);
        Footnote = Texts.Get("DictionarySourceNote");
        HasDictionaryResult = true;
        await ShowExistingAsync(entry.Headword);
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ReanalyzeAsync(ExplanationDepth newDepth)
    {
        depth = newDepth;
        await AnalyzeAsync();
    }

    private async Task AnalyzeAsync()
    {
        if (request is null)
        {
            return;
        }

        IsAskingAi = true;
        ErrorMessage = string.Empty;
        ContentChanged?.Invoke(this, EventArgs.Empty);
        AnalysisOptions options = new(depth, request.PrivateSource);
        AnalysisResult<WordInContext> response = await analysis.ExplainWordAsync(request.Text, request.Context ?? request.Text, options);
        IsAskingAi = false;

        if (response.Value is not WordInContext value)
        {
            ErrorMessage = Texts.AnalysisError(response.Status);
            ContentChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        aiResult = value;
        MeaningInContext = value.MeaningInContext;
        SentenceTranslation = request.Context is null ? string.Empty : value.SentenceTranslation;
        MemoryHook = value.MemoryHook;
        if (!HasDictionaryResult)
        {
            Lemma = value.Lemma;
            PartOfSpeech = value.PartOfSpeech;
            SelectedFormNote = FormNote(value.Lemma);
            Parts.Clear();
            Parts.Add(new DictionaryPartRow(value.PartOfSpeech, string.Join(Environment.NewLine, value.Meanings.Select((m, i) => $"{i + 1}. {m}"))));
            await ShowExistingAsync(value.Lemma);
        }

        Footnote = $"{Texts.LevelNote(settings.Current.Level)} · {(response.FromCache ? Texts.Get("FromCacheNote") : Texts.ProviderNote(Texts.ProviderAndModel(response.Provider!)))}";
        HasAiResult = true;
        if (SaveItem)
        {
            await ResaveAsync();
        }

        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ShowExistingAsync(string lemma)
    {
        ExistingItem? existing = await notebook.FindAsync(Kind(lemma), lemma);
        ExistingNotice = existing is null ? string.Empty : Texts.ExistingNotice(existing.CreatedAt);
    }

    private string FormNote(string lemma) =>
        request is null || string.Equals(TermNormalizer.Normalize(request.Text), TermNormalizer.Normalize(lemma), StringComparison.Ordinal)
            ? string.Empty
            : Texts.SelectedFormNote(request.Text);

    private async Task ApplySaveAsync(bool save)
    {
        if (!save)
        {
            SaveStatus = await saveSlot.UndoAsync() ? string.Empty : Texts.Get("SaveFailed");
            return;
        }

        if (CurrentEntry() is NotebookEntry item)
        {
            ShowSaveResult(await saveSlot.SaveAsync([item]));
        }
    }

    // The meaning or the context changed while the box is ticked: the saved item is replaced in one step.
    private async Task ResaveAsync()
    {
        if (CurrentEntry() is NotebookEntry item)
        {
            ShowSaveResult(await saveSlot.ReplaceAsync([item]));
        }
    }

    private NotebookEntry? CurrentEntry()
    {
        if (request is null || !CanSave)
        {
            return null;
        }

        string sentence = request.Context ?? string.Empty;
        EntryContext? context = SaveContext && sentence.Length > 0
            ? new EntryContext(sentence, SelectedFormNote.Length > 0 ? request.Text : null, request.ProcessName)
            : null;
        string meaning = aiResult is { MeaningInContext.Length: > 0 } ? aiResult.MeaningInContext
            : entry is not null ? string.Join("; ", entry.Parts.SelectMany(p => p.Senses).Take(MaxSensesPerPart))
            : string.Join("; ", aiResult!.Meanings);
        string? explanation = aiResult is null ? null : JsonSerializer.Serialize(aiResult, AnalysisService.SerializerOptions);
        return new NotebookEntry(Kind(Lemma), Lemma, meaning, explanation, context);
    }

    private void ShowSaveResult(bool saved) =>
        SaveStatus = !saved ? Texts.Get("SaveFailed")
            : saveSlot.LastOutcome == SaveOutcome.MergedIntoExisting ? Texts.Get("MergedStatus")
            : Texts.Get("SavedStatus");

    private async Task SpeakAsync(Accent accent)
    {
        string text = Lemma.Length > 0 ? Lemma : Selected;
        if (!await speech.SpeakAsync(text, accent))
        {
            ErrorMessage = Texts.Get("MissingVoice");
        }
    }

    private static ItemKind Kind(string lemma) => lemma.Trim().Contains(' ', StringComparison.Ordinal) ? ItemKind.Phrase : ItemKind.Word;
}