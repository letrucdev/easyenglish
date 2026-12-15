using System.Collections.ObjectModel;
using System.Text.Json;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.App.ViewModels;

public sealed partial class WordPopupViewModel(
    AnalysisService analysis,
    NotebookService notebook,
    SpeechService speech,
    SettingsStore settings) : ObservableObject
{
    private readonly SaveSlot saveSlot = new(notebook);
    private PopupRequest? request;
    private WordInContext? result;
    private ExplanationDepth depth = ExplanationDepth.Standard;

    public event EventHandler? ContentChanged;

    public ObservableCollection<string> Meanings { get; } = [];

    public string ClipboardText => MeaningInContext.Length > 0 ? MeaningInContext : string.Join("; ", Meanings);

    [ObservableProperty]
    public partial string Selected { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Lemma { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PartOfSpeech { get; set; } = string.Empty;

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
    public partial string ExistingNotice { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SaveStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool HasResult { get; set; }

    [ObservableProperty]
    public partial bool SaveItem { get; set; }

    [ObservableProperty]
    public partial bool SaveContext { get; set; } = true;

    public async Task LoadAsync(PopupRequest popupRequest)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        request = popupRequest;
        depth = ExplanationDepth.Standard;
        Selected = popupRequest.Text;
        Lemma = popupRequest.Text;
        PartOfSpeech = string.Empty;
        SelectedFormNote = string.Empty;
        HasResult = false;
        ContextSentence = popupRequest.Context ?? string.Empty;
        SaveItem = false;
        SaveStatus = string.Empty;
        ExistingNotice = string.Empty;
        await AnalyzeAsync();
        if (popupRequest.AutoSave && HasResult)
        {
            SaveItem = true;
        }

        if (HasResult && settings.Current.AutoPronounce)
        {
            await speech.SpeakAsync(Lemma, settings.Current.DefaultAccent);
        }
    }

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

        IsLoading = true;
        ErrorMessage = string.Empty;
        ContentChanged?.Invoke(this, EventArgs.Empty);
        AnalysisOptions options = new(depth, request.PrivateSource);
        AnalysisResult<WordInContext> response = await analysis.ExplainWordAsync(request.Text, request.Context ?? request.Text, options);
        IsLoading = false;

        if (response.Value is not WordInContext value)
        {
            HasResult = false;
            ErrorMessage = Texts.AnalysisError(response.Status);
            ContentChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        result = value;
        Lemma = value.Lemma;
        PartOfSpeech = value.PartOfSpeech;
        MeaningInContext = value.MeaningInContext;
        SentenceTranslation = request.Context is null ? string.Empty : value.SentenceTranslation;
        MemoryHook = value.MemoryHook;
        Meanings.Clear();
        foreach (string meaning in value.Meanings)
        {
            Meanings.Add(meaning);
        }

        SelectedFormNote = string.Equals(TermNormalizer.Normalize(request.Text), TermNormalizer.Normalize(value.Lemma), StringComparison.Ordinal)
            ? string.Empty
            : Texts.SelectedFormNote(request.Text);
        Footnote = $"{Texts.LevelNote(settings.Current.Level)} · {(response.FromCache ? Texts.Get("FromCacheNote") : Texts.ProviderNote(Texts.ProviderAndModel(response.Provider!)))}";
        HasResult = true;

        ExistingItem? existing = await notebook.FindAsync(Kind(value.Lemma), value.Lemma);
        ExistingNotice = existing is null ? string.Empty : Texts.ExistingNotice(existing.CreatedAt);
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ApplySaveAsync(bool save)
    {
        if (!save)
        {
            await saveSlot.UndoAsync();
            SaveStatus = string.Empty;
            return;
        }

        if (result is null || request is null)
        {
            return;
        }

        string sentence = request.Context ?? string.Empty;
        EntryContext? context = SaveContext && sentence.Length > 0
            ? new EntryContext(sentence, SelectedFormNote.Length > 0 ? request.Text : null, request.ProcessName)
            : null;
        string meaning = result.MeaningInContext.Length > 0 ? result.MeaningInContext : string.Join("; ", result.Meanings);
        NotebookEntry entry = new(Kind(result.Lemma), result.Lemma, meaning, JsonSerializer.Serialize(result, AnalysisService.SerializerOptions), context);
        await saveSlot.SaveAsync([entry]);
        SaveStatus = saveSlot.LastOutcome == SaveOutcome.MergedIntoExisting ? Texts.Get("MergedStatus") : Texts.Get("SavedStatus");
    }

    private async Task ResaveAsync()
    {
        await saveSlot.UndoAsync();
        await ApplySaveAsync(true);
    }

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