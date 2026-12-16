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

// A row starts with the saved state it is given, without saving again; only the learner's ticks call onToggle.
public sealed partial class WordRowViewModel : ObservableObject
{
    private readonly Func<WordRowViewModel, bool, Task> onToggle;
    private readonly bool ready;

    public WordRowViewModel(WordMeaning word, Func<WordRowViewModel, bool, Task> onToggle, bool isSaved = false)
    {
        Text = word.Text;
        Lemma = word.Lemma;
        Meaning = word.Meaning;
        PartOfSpeech = word.PartOfSpeech;
        this.onToggle = onToggle;
        IsSaved = isSaved;
        ready = true;
    }

    public string Text { get; }

    public string Lemma { get; }

    public string Meaning { get; }

    public string PartOfSpeech { get; }

    [ObservableProperty]
    public partial bool IsSaved { get; set; }

    partial void OnIsSavedChanged(bool value)
    {
        if (ready)
        {
            _ = onToggle(this, value);
        }
    }
}

public sealed record SegmentRow(string Text, SegmentRole Role, string RoleLabel);

// Sentence popup: dictionary meanings of its words at once; translation and grammar only when the user asks the AI.
public sealed partial class SentencePopupViewModel(
    DictionaryService dictionary,
    AnalysisService analysis,
    NotebookService notebook,
    SpeechService speech,
    SettingsStore settings) : ObservableObject
{
    private readonly SaveSlot sentenceSlot = new(notebook);
    private readonly SaveSlot structureSlot = new(notebook);
    private readonly SaveSlot grammarSlot = new(notebook);
    private readonly SaveSlot tensesSlot = new(notebook);
    private readonly Dictionary<WordRowViewModel, SaveSlot> wordSlots = [];
    private PopupRequest? request;
    private SentenceAnalysis? result;
    private ExplanationDepth depth = ExplanationDepth.Standard;

    public event EventHandler? ContentChanged;

    public ObservableCollection<WordRowViewModel> Words { get; } = [];

    public ObservableCollection<SegmentRow> Segments { get; } = [];

    public ObservableCollection<GrammarPoint> Grammar { get; } = [];

    public ObservableCollection<TenseUse> Tenses { get; } = [];

    [ObservableProperty]
    public partial string Sentence { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Translation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Pattern { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Footnote { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SaveStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    public partial bool IsAskingAi { get; set; }

    [ObservableProperty]
    public partial bool HasResult { get; set; }

    [ObservableProperty]
    public partial string WordsSource { get; set; } = string.Empty;

    public bool CanAskAi => !IsAskingAi && !HasResult;

    [ObservableProperty]
    public partial bool SaveSentence { get; set; }

    [ObservableProperty]
    public partial bool SaveStructure { get; set; }

    [ObservableProperty]
    public partial bool SaveGrammar { get; set; }

    [ObservableProperty]
    public partial bool SaveTenses { get; set; }

    public async Task LoadAsync(PopupRequest popupRequest)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        request = popupRequest;
        depth = ExplanationDepth.Standard;
        Sentence = popupRequest.Text;
        SaveSentence = SaveStructure = SaveGrammar = SaveTenses = false;
        SaveStatus = ErrorMessage = Translation = Pattern = Footnote = string.Empty;
        HasResult = false;
        result = null;
        Words.Clear();
        wordSlots.Clear();
        Segments.Clear();
        Grammar.Clear();
        Tenses.Clear();
        await LookUpWordsAsync();
    }

    public string ClipboardText => Translation.Length > 0 ? Translation : Sentence;

    [RelayCommand]
    private Task AskAiAsync() => AnalyzeAsync();

    [RelayCommand]
    private Task SimplerAsync() => ReanalyzeAsync(ExplanationDepth.Simpler);

    [RelayCommand]
    private Task MoreDetailAsync() => ReanalyzeAsync(ExplanationDepth.MoreDetail);

    [RelayCommand]
    private Task RetryAsync() => AnalyzeAsync();

    [RelayCommand]
    private async Task SpeakSentenceAsync()
    {
        if (!await speech.SpeakAsync(Sentence, settings.Current.DefaultAccent))
        {
            ErrorMessage = Texts.Get("MissingVoice");
        }
    }

    partial void OnSaveSentenceChanged(bool value) => _ = ToggleAsync(sentenceSlot, value, SentenceEntries);

    partial void OnSaveStructureChanged(bool value) => _ = ToggleAsync(structureSlot, value, StructureEntries);

    partial void OnSaveGrammarChanged(bool value) => _ = ToggleAsync(grammarSlot, value, GrammarEntries);

    partial void OnSaveTensesChanged(bool value) => _ = ToggleAsync(tensesSlot, value, TenseEntries);

    partial void OnIsAskingAiChanged(bool value) => OnPropertyChanged(nameof(CanAskAi));

    partial void OnHasResultChanged(bool value) => OnPropertyChanged(nameof(CanAskAi));

    private async Task LookUpWordsAsync()
    {
        IsLookingUp = true;
        ContentChanged?.Invoke(this, EventArgs.Empty);
        IReadOnlyList<DictionaryWord> words = await dictionary.LookupWordsAsync(Sentence);
        IsLookingUp = false;
        FillWords(words.Select(w => new WordMeaning(w.Text, w.Headword, w.Meaning, w.PartOfSpeech.ToLowerInvariant())));
        WordsSource = Texts.Get(dictionary.IsAvailable ? "DictionarySourceNote" : "DictionaryMissing");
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
        AnalysisResult<SentenceAnalysis> response = await analysis.AnalyzeSentenceAsync(request.Text, new AnalysisOptions(depth, request.PrivateSource));
        IsAskingAi = false;

        if (response.Value is not SentenceAnalysis value)
        {
            ErrorMessage = Texts.AnalysisError(response.Status);
            ContentChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        result = value;
        Translation = value.Translation;
        Pattern = value.Structure.Pattern;
        FillWords(value.Words);
        WordsSource = string.Empty;
        Fill(Segments, value.Structure.Segments.Select(s => new SegmentRow(s.Text, s.Role, Texts.Role(s.Role))));
        Fill(Grammar, value.Grammar);
        Fill(Tenses, value.Tenses);
        Footnote = $"{Texts.LevelNote(settings.Current.Level)} · {(response.FromCache ? Texts.Get("FromCacheNote") : Texts.ProviderNote(Texts.ProviderAndModel(response.Provider!)))}";
        HasResult = true;
        if (request.AutoSave)
        {
            SaveSentence = true;
        }

        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ToggleWordAsync(WordRowViewModel row, bool save)
    {
        if (!wordSlots.TryGetValue(row, out SaveSlot? slot))
        {
            slot = new SaveSlot(notebook);
            wordSlots[row] = slot;
        }

        await ToggleAsync(slot, save, () => [new NotebookEntry(KindOf(row.Lemma), row.Lemma, row.Meaning, null, Context(row.Text))]);
    }

    private async Task ToggleAsync(SaveSlot slot, bool save, Func<IEnumerable<NotebookEntry>> entries)
    {
        bool done = save ? await slot.SaveAsync(entries()) : await slot.UndoAsync();
        int saved = sentenceSlot.Count + structureSlot.Count + grammarSlot.Count + tensesSlot.Count + wordSlots.Values.Sum(s => s.Count);
        SaveStatus = !done ? Texts.Get("SaveFailed") : saved == 0 ? string.Empty : Texts.SavedCountStatus(saved);
    }

    // The AI lists the words again: a word already ticked keeps its tick and its save (D10), and a ticked word the AI
    // left out stays listed so it can still be unticked.
    private void FillWords(IEnumerable<WordMeaning> words)
    {
        Dictionary<string, WordRowViewModel> ticked = Words
            .Where(r => r.IsSaved && wordSlots.ContainsKey(r))
            .GroupBy(r => TermNormalizer.Normalize(r.Lemma))
            .ToDictionary(g => g.Key, g => g.First());
        Dictionary<WordRowViewModel, SaveSlot> keptSlots = ticked.Values.ToDictionary(r => r, r => wordSlots[r]);
        wordSlots.Clear();
        Words.Clear();
        foreach (WordMeaning word in words)
        {
            if (ticked.Remove(TermNormalizer.Normalize(word.Lemma), out WordRowViewModel? previous))
            {
                WordRowViewModel row = new(word, ToggleWordAsync, isSaved: true);
                wordSlots[row] = keptSlots[previous];
                Words.Add(row);
            }
            else
            {
                Words.Add(new WordRowViewModel(word, ToggleWordAsync));
            }
        }

        foreach (WordRowViewModel leftOut in ticked.Values)
        {
            wordSlots[leftOut] = keptSlots[leftOut];
            Words.Add(leftOut);
        }
    }

    private IEnumerable<NotebookEntry> SentenceEntries() =>
        [new(ItemKind.Sentence, Sentence, Translation, JsonSerializer.Serialize(result, AnalysisService.SerializerOptions), Context(null))];

    private IEnumerable<NotebookEntry> StructureEntries()
    {
        string meaning = result!.Grammar.Count > 0 ? result.Grammar[0].Name : Translation;
        return [new(ItemKind.Structure, Pattern, meaning, null, Context(null))];
    }

    private IEnumerable<NotebookEntry> GrammarEntries() =>
        result!.Grammar.Select(g => new NotebookEntry(ItemKind.Grammar, g.Name, g.Explanation, null, Context(null)));

    private IEnumerable<NotebookEntry> TenseEntries() =>
        result!.Tenses.Select(t => new NotebookEntry(ItemKind.Tense, t.TenseName, t.Explanation, null, Context(t.VerbPhrase)));

    private EntryContext Context(string? surfaceForm) => new(Sentence, surfaceForm, request?.ProcessName);

    private static ItemKind KindOf(string lemma) => lemma.Trim().Contains(' ', StringComparison.Ordinal) ? ItemKind.Phrase : ItemKind.Word;

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (T item in items)
        {
            target.Add(item);
        }
    }
}