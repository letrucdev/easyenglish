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

// Word or phrase popup: the offline dictionary answers at once; the AI is called only when the user asks (D7 revised).
public sealed partial class WordPopupViewModel(
    DictionaryService dictionary,
    AnalysisService analysis,
    NotebookService notebook,
    SpeechService speech,
    SettingsStore settings) : AiPopupViewModel(speech, settings)
{
    private const int MaxSensesPerPart = 4;

    private readonly SaveSlot saveSlot = new(notebook);
    private bool unticking;
    private DictionaryEntry? entry;
    private WordInContext? aiResult;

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
    public partial string NotFoundMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ExistingNotice { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SaveStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    public partial bool HasDictionaryResult { get; set; }

    [ObservableProperty]
    public partial bool SaveItem { get; set; }

    [ObservableProperty]
    public partial bool SaveContext { get; set; } = true;

    public bool CanSave => HasDictionaryResult || HasAiResult;

    public async Task LoadAsync(PopupRequest popupRequest)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        Request = popupRequest;
        entry = null;
        aiResult = null;
        Selected = popupRequest.Text;
        Lemma = popupRequest.Text;
        PartOfSpeech = IpaUs = IpaUk = SelectedFormNote = string.Empty;
        MeaningInContext = SentenceTranslation = MemoryHook = string.Empty;
        NotFoundMessage = ExistingNotice = SaveStatus = string.Empty;
        HasDictionaryResult = false;
        ResetAi();
        Parts.Clear();
        PhraseWords.Clear();
        ContextSentence = popupRequest.Context ?? string.Empty;
        SaveItem = false;

        await LookUpAsync();
        if (popupRequest.AutoSave && CanSave)
        {
            SaveItem = true;
        }

        if (Settings.Current.AutoPronounce)
        {
            await SpeakAsync(Lemma, Settings.Current.DefaultAccent);
        }
    }

    protected override async Task AnalyzeAsync()
    {
        if (Request is null
            || await AskAsync<WordInContext>((text, options) => analysis.ExplainWordAsync(text, Request.Context ?? text, options)) is not { Value: WordInContext value })
        {
            return;
        }

        aiResult = value;
        MeaningInContext = value.MeaningInContext;
        SentenceTranslation = Request.Context is null ? string.Empty : value.SentenceTranslation;
        MemoryHook = value.MemoryHook;
        if (!HasDictionaryResult)
        {
            Lemma = value.Lemma;
            PartOfSpeech = value.PartOfSpeech;
            SelectedFormNote = FormNote(value.Lemma);
            Parts.Fill([new DictionaryPartRow(value.PartOfSpeech, Texts.NumberedLines(value.Meanings))]);
            await ShowExistingAsync(value.Lemma);
        }

        if (SaveItem)
        {
            await ResaveAsync();
        }

        RaiseContentChanged();
    }

    protected override void OnAiResultChanged() => OnPropertyChanged(nameof(CanSave));

    [RelayCommand]
    private Task SpeakAmericanAsync() => SpeakAsync(SpokenText, Accent.American);

    [RelayCommand]
    private Task SpeakBritishAsync() => SpeakAsync(SpokenText, Accent.British);

    private string SpokenText => Lemma.Length > 0 ? Lemma : Selected;

    partial void OnSaveItemChanged(bool value) => ApplySaveAsync(value).Forget();

    partial void OnSaveContextChanged(bool value)
    {
        if (SaveItem)
        {
            ResaveAsync().Forget();
        }
    }

    partial void OnHasDictionaryResultChanged(bool value) => OnPropertyChanged(nameof(CanSave));

    private async Task LookUpAsync()
    {
        if (Request is null)
        {
            return;
        }

        IsLookingUp = true;
        RaiseContentChanged();
        entry = await dictionary.LookupAsync(Request.Text);
        IReadOnlyList<DictionaryWord> words = entry is null && Request.Text.Contains(' ', StringComparison.Ordinal)
            ? await dictionary.LookupWordsAsync(Request.Text)
            : [];
        IsLookingUp = false;

        if (entry is null)
        {
            PhraseWords.Fill(words);
            NotFoundMessage = !dictionary.IsAvailable ? Texts.DictionaryMissing : words.Count > 0 ? Texts.PhraseNotInDictionary : Texts.NotInDictionary;
            RaiseContentChanged();
            return;
        }

        Lemma = entry.Headword;
        PartOfSpeech = Texts.JoinPairs(entry.Parts.Select(p => p.PartOfSpeech.ToLowerInvariant()));
        IpaUs = entry.IpaUs ?? string.Empty;
        IpaUk = entry.IpaUk ?? string.Empty;
        Parts.Fill(entry.Parts.Select(part => new DictionaryPartRow(part.PartOfSpeech, Texts.NumberedLines(part.Senses.Take(MaxSensesPerPart)))));
        SelectedFormNote = FormNote(entry.Headword);
        Footnote = Texts.DictionarySourceNote;
        HasDictionaryResult = true;
        await ShowExistingAsync(entry.Headword);
        RaiseContentChanged();
    }

    private async Task ShowExistingAsync(string lemma)
    {
        ExistingItem? existing = await notebook.FindAsync(ItemKinds.ForTerm(lemma), lemma);
        ExistingNotice = existing is null ? string.Empty : Texts.ExistingNotice(existing.CreatedAt);
    }

    private string FormNote(string lemma) =>
        Request is null || string.Equals(TermNormalizer.Normalize(Request.Text), TermNormalizer.Normalize(lemma), StringComparison.Ordinal)
            ? string.Empty
            : Texts.SelectedFormNote(Request.Text);

    private async Task ApplySaveAsync(bool save)
    {
        if (unticking)
        {
            return;
        }

        if (!save)
        {
            SaveStatus = await saveSlot.UndoAsync() ? string.Empty : Texts.SaveFailed;
            return;
        }

        if (CurrentEntry() is NotebookEntry item)
        {
            bool saved = await saveSlot.SaveAsync([item]);
            if (!saved)
            {
                await UntickAfterFailureAsync();
            }

            ShowSaveResult(saved);
        }
    }

    // The meaning or the context changed while the box is ticked: the saved item is replaced in one step.
    private async Task ResaveAsync()
    {
        if (CurrentEntry() is NotebookEntry item)
        {
            bool saved = await saveSlot.ReplaceAsync([item]);
            if (!saved)
            {
                await UntickAfterFailureAsync();
            }

            ShowSaveResult(saved);
        }
    }

    // D10: the box and the notebook agree after a failed write. Whatever this slot still holds is undone (queued after
    // any save started meanwhile), then the box goes back to unticked without starting a second undo; if even the undo
    // fails, the box stays ticked over what is still saved, so unticking can try again.
    private async Task UntickAfterFailureAsync()
    {
        if (!await saveSlot.UndoAsync())
        {
            return;
        }

        unticking = true;
        SaveItem = false;
        unticking = false;
    }

    private NotebookEntry? CurrentEntry()
    {
        if (Request is null || !CanSave)
        {
            return null;
        }

        string sentence = Request.Context ?? string.Empty;
        EntryContext? context = SaveContext && sentence.Length > 0
            ? new EntryContext(sentence, SelectedFormNote.Length > 0 ? Request.Text : null, Request.ProcessName)
            : null;
        string meaning = aiResult is { MeaningInContext.Length: > 0 } ? aiResult.MeaningInContext
            : entry is not null ? Texts.MeaningList(entry.Parts.SelectMany(p => p.Senses).Take(MaxSensesPerPart))
            : Texts.MeaningList(aiResult!.Meanings);
        string? explanation = aiResult is null ? null : JsonSerializer.Serialize(aiResult, AnalysisService.SerializerOptions);
        return new NotebookEntry(ItemKinds.ForTerm(Lemma), Lemma, meaning, explanation, context);
    }

    private void ShowSaveResult(bool saved) =>
        SaveStatus = !saved ? Texts.SaveFailed
            : saveSlot.LastOutcome == SaveOutcome.MergedIntoExisting ? Texts.MergedStatus
            : Texts.SavedStatus;
}