using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Capture;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

namespace EasyEnglish.App.ViewModels;

public sealed partial class NotebookRowViewModel(NotebookRow row) : ObservableObject
{
    public long Id { get; } = row.Id;

    public string Term { get; } = row.Term;

    public string KindText { get; } = Texts.Kind(row.Kind);

    public bool IsLeech { get; } = row.IsLeech;

    [ObservableProperty]
    public partial string Meaning { get; set; } = row.Meaning;

    // ListView reads this as the row's accessible name; the type name would be read otherwise.
    public override string ToString() => Texts.NotebookRowName(Term, KindText, IsLeech);
}

public sealed record ContextRow(string Sentence, string Source);

public sealed partial class NotebookViewModel(
    NotebookService notebook,
    AnalysisService analysis,
    SpeechService speech,
    SettingsStore settings) : ObservableObject
{
    private static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(250);

    private int searchVersion;
    private bool autoSelecting;
    private NotebookDetail? detail;
    private int loadVersion;

    // "All kinds" (no filter) first, then each kind.
    public static IReadOnlyList<ChoiceItem> KindFilters { get; } =
        [new Choice<ItemKind?>(null, Texts.KindAll), .. Enum.GetValues<ItemKind>().Select(k => new Choice<ItemKind?>(k, Texts.Kind(k)))];

    // The meaning box stops at the column size; NotebookService checks it again as the one rule (NotebookLimits).
    public static int MeaningMaxLength => NotebookLimits.MeaningMaxLength;

    public ObservableCollection<NotebookRowViewModel> Rows { get; } = [];

    public ObservableCollection<ContextRow> Contexts { get; } = [];

    public ObservableCollection<HookExample> HookExamples { get; } = [];

    [ObservableProperty]
    public partial string Search { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int KindIndex { get; set; }

    [ObservableProperty]
    public partial bool OnlyLeeches { get; set; }

    [ObservableProperty]
    public partial string CountText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool IsNotebookEmpty { get; set; }

    [ObservableProperty]
    public partial bool HasNoMatches { get; set; }

    [ObservableProperty]
    public partial NotebookRowViewModel? SelectedRow { get; set; }

    [ObservableProperty]
    public partial bool HasDetail { get; set; }

    [ObservableProperty]
    public partial string DetailTerm { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DetailKind { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DetailSavedOn { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool DetailIsLeech { get; set; }

    [ObservableProperty]
    public partial string LeechMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveMeaning))]
    public partial string EditableMeaning { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveMeaning))]
    public partial string SavedMeaning { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MeaningStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ScheduleText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatsText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MemoryHook { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsGeneratingHook { get; set; }

    [ObservableProperty]
    public partial string HookError { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SpeechError { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool CanSpeak { get; set; }

    public bool HasContexts => Contexts.Count > 0;

    public bool CanSaveMeaning =>
        HasDetail && EditableMeaning.Trim().Length > 0
        && !string.Equals(EditableMeaning.Trim(), SavedMeaning, StringComparison.Ordinal);

    public Task LoadAsync() => ReloadAsync(keepSelection: true);

    public async Task<bool> DeleteSelectedAsync()
    {
        if (detail is null)
        {
            return false;
        }

        long id = detail.Id;
        await notebook.DeleteAsync(id);
        ClearDetail();
        await ReloadAsync(keepSelection: false);
        return true;
    }

    public void CloseDetail() => SelectedRow = null;

    // Set by the page: true when the list and the detail are side by side.
    public bool AutoSelectFirst { get; set; }

    // True while the selected item was picked by EnsureSelection rather than by the user.
    public bool SelectionIsAutomatic { get; private set; }

    public void EnsureSelection()
    {
        if (AutoSelectFirst && SelectedRow is null && Rows.Count > 0)
        {
            autoSelecting = true;
            SelectedRow = Rows[0];
            autoSelecting = false;
            SelectionIsAutomatic = true;
        }
    }

    partial void OnSearchChanged(string value) => DelayedReloadAsync().Forget();

    partial void OnKindIndexChanged(int value) => ReloadAsync(keepSelection: true).Forget();

    partial void OnOnlyLeechesChanged(bool value) => ReloadAsync(keepSelection: true).Forget();

    partial void OnSelectedRowChanged(NotebookRowViewModel? value)
    {
        if (!autoSelecting)
        {
            SelectionIsAutomatic = false;
        }

        if (value is null)
        {
            ClearDetail();
        }
        else if (detail?.Id != value.Id)
        {
            LoadDetailAsync(value.Id).Forget();
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        Search = string.Empty;
        KindIndex = 0;
        OnlyLeeches = false;
    }

    [RelayCommand]
    private async Task SaveMeaningAsync()
    {
        if (detail is null || !CanSaveMeaning)
        {
            return;
        }

        string meaning = EditableMeaning.Trim();
        await notebook.UpdateMeaningAsync(detail.Id, meaning);
        SavedMeaning = meaning;
        EditableMeaning = meaning;
        MeaningStatus = Texts.MeaningSavedStatus;
        if (Rows.FirstOrDefault(r => r.Id == detail.Id) is { } row)
        {
            row.Meaning = meaning;
        }
    }

    // D22: an often-forgotten item gets a new memory hook from the AI, asked for only when the user presses the button (D7).
    [RelayCommand]
    private async Task GenerateHookAsync()
    {
        if (detail is null || IsGeneratingHook)
        {
            return;
        }

        long id = detail.Id;
        HookError = string.Empty;
        IsGeneratingHook = true;
        try
        {
            AnalysisResult<MemoryHook> result = await analysis.CreateMemoryHookAsync(
                detail.Term,
                SavedMeaning,
                string.IsNullOrWhiteSpace(MemoryHook) ? null : MemoryHook,
                new AnalysisOptions(ExplanationDepth.Standard, PrivateSource: ProcessRules.AnyFromPrivateApp(detail.Contexts.Select(c => c.SourceApp), settings.Current.PrivateApps)));
            if (result is { Status: AnalysisStatus.Success, Value: { } hook })
            {
                await notebook.SaveMemoryHookAsync(id, hook);
                if (detail?.Id == id)
                {
                    ShowHook(hook.Hook, hook.Examples);
                }
            }
            else
            {
                HookError = Texts.AnalysisError(result.Status);
            }
        }
        finally
        {
            IsGeneratingHook = false;
        }
    }

    [RelayCommand]
    private async Task SpeakAsync()
    {
        if (detail is not null && !await speech.SpeakAsync(detail.Term, settings.Current.DefaultAccent))
        {
            SpeechError = Texts.MissingVoice;
        }
    }

    // Waits for a pause in typing; only the last keystroke's search runs.
    private async Task DelayedReloadAsync()
    {
        int version = ++searchVersion;
        await Task.Delay(SearchDelay);
        if (version == searchVersion)
        {
            await ReloadAsync(keepSelection: true);
        }
    }

    private async Task ReloadAsync(bool keepSelection)
    {
        int version = ++loadVersion;
        long? selectedId = keepSelection ? SelectedRow?.Id ?? detail?.Id : null;
        ItemKind? kind = Choices.ValueAt<ItemKind?>(KindFilters, KindIndex, null);
        NotebookQuery query = new(Search, kind, OnlyLeeches);
        bool filtered = !string.IsNullOrWhiteSpace(Search) || kind is not null || OnlyLeeches;
        IsLoading = true;
        IReadOnlyList<NotebookRow> rows;
        int total;
        try
        {
            rows = await notebook.ListAsync(query);
            total = filtered ? await notebook.CountAsync() : rows.Count;
        }
        finally
        {
            if (version == loadVersion)
            {
                IsLoading = false;
            }
        }

        if (version != loadVersion)
        {
            // A newer search started while this one was running; its result wins.
            return;
        }

        Rows.Clear();
        foreach (NotebookRow row in rows)
        {
            Rows.Add(new NotebookRowViewModel(row));
        }

        IsNotebookEmpty = total == 0;
        HasNoMatches = total > 0 && rows.Count == 0;
        CountText = rows.Count == total ? Texts.ItemCount(total) : Texts.FilteredCount(rows.Count, total);
        bool wasAutomatic = SelectionIsAutomatic;
        SelectedRow = selectedId is long id ? Rows.FirstOrDefault(r => r.Id == id) : null;
        SelectionIsAutomatic = SelectedRow is not null && wasAutomatic;
        EnsureSelection();
    }

    private async Task LoadDetailAsync(long id)
    {
        NotebookDetail? loaded = await notebook.GetAsync(id);
        if (loaded is null || SelectedRow?.Id != id)
        {
            return;
        }

        detail = loaded;
        DetailTerm = loaded.Term;
        DetailKind = Texts.Kind(loaded.Kind);
        DetailSavedOn = Texts.SavedOn(loaded.CreatedAt);
        DetailIsLeech = loaded.Card.IsLeech;
        LeechMessage = loaded.Card.IsLeech ? Texts.LeechMessage(loaded.Card.Lapses) : string.Empty;
        SavedMeaning = loaded.Meaning;
        EditableMeaning = loaded.Meaning;
        MeaningStatus = string.Empty;
        ScheduleText = Texts.Schedule(loaded.Card.Memory);
        StatsText = Texts.ReviewStats(loaded.Card.Reps, loaded.Card.Lapses);
        CanSpeak = loaded.Kind.CanBeReadAloud();
        HookError = string.Empty;
        SpeechError = string.Empty;
        ShowHook(loaded.MemoryHook, loaded.HookExamples);
        Contexts.Clear();
        foreach (ItemContext context in loaded.Contexts)
        {
            Contexts.Add(new ContextRow(context.Sentence, Texts.ContextSource(context.SourceApp, context.CapturedAt)));
        }

        OnPropertyChanged(nameof(HasContexts));
        HasDetail = true;
        OnPropertyChanged(nameof(CanSaveMeaning));
    }

    private void ShowHook(string? hook, IReadOnlyList<HookExample> examples)
    {
        MemoryHook = hook ?? string.Empty;
        HookExamples.Clear();
        foreach (HookExample example in examples)
        {
            HookExamples.Add(example);
        }
    }

    private void ClearDetail()
    {
        detail = null;
        HasDetail = false;
        Contexts.Clear();
        HookExamples.Clear();
        OnPropertyChanged(nameof(CanSaveMeaning));
    }
}