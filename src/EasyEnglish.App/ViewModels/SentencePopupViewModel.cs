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
            onToggle(this, value).Forget();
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
    SettingsStore settings) : AiPopupViewModel(speech, settings)
{
    private readonly SaveSlot sentenceSlot = new(notebook);
    private readonly SaveSlot structureSlot = new(notebook);
    private readonly SaveSlot grammarSlot = new(notebook);
    private readonly SaveSlot tensesSlot = new(notebook);
    private readonly Dictionary<WordRowViewModel, SaveSlot> wordSlots = [];
    private bool unticking;
    private SentenceAnalysis? result;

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
    public partial string SaveStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    public partial string WordsSource { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SaveSentence { get; set; }

    [ObservableProperty]
    public partial bool SaveStructure { get; set; }

    [ObservableProperty]
    public partial bool SaveGrammar { get; set; }

    [ObservableProperty]
    public partial bool SaveTenses { get; set; }

    public string ClipboardText => Translation.Length > 0 ? Translation : Sentence;

    public async Task LoadAsync(PopupRequest popupRequest)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        Request = popupRequest;
        Sentence = popupRequest.Text;
        SaveSentence = SaveStructure = SaveGrammar = SaveTenses = false;
        SaveStatus = Translation = Pattern = string.Empty;
        ResetAi();
        result = null;
        Words.Clear();
        wordSlots.Clear();
        Segments.Clear();
        Grammar.Clear();
        Tenses.Clear();
        await LookUpWordsAsync();
    }

    protected override async Task AnalyzeAsync()
    {
        if (await AskAsync<SentenceAnalysis>((text, options) => analysis.AnalyzeSentenceAsync(text, options)) is not { Value: SentenceAnalysis value })
        {
            return;
        }

        result = value;
        Translation = value.Translation;
        Pattern = value.Structure.Pattern;
        FillWords(value.Words);
        WordsSource = string.Empty;
        Segments.Fill(value.Structure.Segments.Select(s => new SegmentRow(s.Text, s.Role, Texts.Role(s.Role))));
        Grammar.Fill(value.Grammar);
        Tenses.Fill(value.Tenses);
        if (Request?.AutoSave == true)
        {
            SaveSentence = true;
        }

        RaiseContentChanged();
    }

    [RelayCommand]
    private Task SpeakSentenceAsync() => SpeakAsync(Sentence, Settings.Current.DefaultAccent);

    partial void OnSaveSentenceChanged(bool value) => ToggleAsync(sentenceSlot, value, SentenceEntries, () => SaveSentence = false).Forget();

    partial void OnSaveStructureChanged(bool value) => ToggleAsync(structureSlot, value, StructureEntries, () => SaveStructure = false).Forget();

    partial void OnSaveGrammarChanged(bool value) => ToggleAsync(grammarSlot, value, GrammarEntries, () => SaveGrammar = false).Forget();

    partial void OnSaveTensesChanged(bool value) => ToggleAsync(tensesSlot, value, TenseEntries, () => SaveTenses = false).Forget();

    private async Task LookUpWordsAsync()
    {
        IsLookingUp = true;
        RaiseContentChanged();
        IReadOnlyList<DictionaryWord> words = await dictionary.LookupWordsAsync(Sentence);
        IsLookingUp = false;
        FillWords(words.Select(w => new WordMeaning(w.Text, w.Headword, w.Meaning, w.PartOfSpeech.ToLowerInvariant())));
        WordsSource = dictionary.IsAvailable ? Texts.DictionarySourceNote : Texts.DictionaryMissing;
        RaiseContentChanged();
    }

    private async Task ToggleWordAsync(WordRowViewModel row, bool save)
    {
        if (!wordSlots.TryGetValue(row, out SaveSlot? slot))
        {
            slot = new SaveSlot(notebook);
            wordSlots[row] = slot;
        }

        await ToggleAsync(slot, save, () => [new NotebookEntry(ItemKinds.ForTerm(row.Lemma), row.Lemma, row.Meaning, null, Context(row.Text))], () => row.IsSaved = false);
    }

    // A box ticked while the notebook could not be written goes back to unticked (D10); what part of a list was saved
    // is undone first, and the untick itself starts no second undo.
    private async Task ToggleAsync(SaveSlot slot, bool save, Func<IEnumerable<NotebookEntry>> entries, Action untick)
    {
        if (unticking)
        {
            return;
        }

        bool done = save ? await slot.SaveAsync(entries()) : await slot.UndoAsync();
        // If even the undo fails, the box stays ticked over what is still saved, so unticking can try again.
        if (save && !done && await slot.UndoAsync())
        {
            unticking = true;
            untick();
            unticking = false;
        }

        int saved = sentenceSlot.Count + structureSlot.Count + grammarSlot.Count + tensesSlot.Count + wordSlots.Values.Sum(s => s.Count);
        SaveStatus = !done ? Texts.SaveFailed : saved == 0 ? string.Empty : Texts.SavedCountStatus(saved);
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

    private EntryContext Context(string? surfaceForm) => new(Sentence, surfaceForm, Request?.ProcessName);
}