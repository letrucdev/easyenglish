using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Capture;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.App.ViewModels;

// The memory hook of one item, on the notebook detail and the review answer (D119, D120): any item can ask the AI for
// a hook in a chosen style, only when the learner presses the button (D7); a new hook replaces the one the item has
// only when the learner picks it.
public sealed partial class MemoryHookViewModel(AnalysisService analysis, NotebookService notebook, SettingsStore settings) : ObservableObject
{
    private long itemId;
    private ItemKind kind;
    private string term = string.Empty;
    private string meaning = string.Empty;
    private MemoryHook? candidate;

    // Bumped whenever another item is shown, so an answer that arrives late is dropped.
    private int version;

    // The hook the learner kept for an item, so a page that built the item earlier shows it the next time.
    public event EventHandler<SavedHook>? HookSaved;

    public ObservableCollection<HookExample> Examples { get; } = [];

    public ObservableCollection<HookExample> CandidateExamples { get; } = [];

    [ObservableProperty]
    public partial string Hook { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CandidateHook { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasCandidate { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateCommand))]
    public partial bool IsGenerating { get; set; }

    [ObservableProperty]
    public partial string Error { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAutoStyle), nameof(IsRootsStyle), nameof(IsSoundAlikeStyle), nameof(IsStoryStyle))]
    public partial HookStyle Style { get; set; }

    // Word roots for words and phrases; a pattern formula for sentences and grammar (D119).
    [ObservableProperty]
    public partial string RootsStyleText { get; set; } = Texts.HookStyleRoots;

    public bool IsAutoStyle => Style == HookStyle.Auto;

    public bool IsRootsStyle => Style == HookStyle.Roots;

    public bool IsSoundAlikeStyle => Style == HookStyle.SoundAlike;

    public bool IsStoryStyle => Style == HookStyle.Story;

    public void Show(long id, ItemKind itemKind, string itemTerm, string itemMeaning, string? hook, IReadOnlyList<HookExample> examples)
    {
        version++;
        itemId = id;
        kind = itemKind;
        term = itemTerm;
        meaning = itemMeaning;
        RootsStyleText = itemKind.HasSingleAnswer() ? Texts.HookStyleRoots : Texts.HookStylePattern;
        Error = string.Empty;
        IsGenerating = false;
        ClearCandidate();
        ShowHook(hook ?? string.Empty, examples);
    }

    // The meaning edited in the notebook is what the next hook is asked for.
    public void UpdateMeaning(string itemMeaning) => meaning = itemMeaning;

    public void Clear()
    {
        version++;
        itemId = 0;
        IsGenerating = false;
        ClearCandidate();
        ShowHook(string.Empty, []);
    }

    // The split button's own click asks in the style chosen last; picking a style in its menu asks in that style.
    // Concurrent runs are allowed: another item may be shown while an answer is on its way, and the version check drops it.
    [RelayCommand(CanExecute = nameof(CanGenerate), AllowConcurrentExecutions = true)]
    private async Task GenerateAsync(HookStyle? style)
    {
        if (itemId == 0)
        {
            return;
        }

        Style = style ?? Style;
        int asked = ++version;
        long id = itemId;
        Error = string.Empty;
        IsGenerating = true;
        try
        {
            // The sources are read now: an app may have become private since the item was shown (D87).
            NotebookDetail? detail = await notebook.GetAsync(id);
            if (detail is null || asked != version)
            {
                return;
            }

            bool privateSource = ProcessRules.AnyFromPrivateApp(detail.Contexts.Select(c => c.SourceApp), settings.Current.PrivateApps);
            MemoryHookRequest request = new(term, kind, meaning, Hook.Length > 0 ? Hook : null, Style);
            AnalysisResult<MemoryHook> result = await analysis.CreateMemoryHookAsync(request, new AnalysisOptions(ExplanationDepth.Standard, privateSource));
            if (asked != version)
            {
                return;
            }

            if (result is not { Status: AnalysisStatus.Success, Value: { } hook })
            {
                Error = Texts.AnalysisError(result.Status);
            }
            else if (Hook.Length == 0)
            {
                // Nothing to compare with: the first hook is kept at once.
                await SaveAsync(id, hook);
            }
            else
            {
                candidate = hook;
                CandidateHook = hook.Hook;
                Replace(CandidateExamples, hook.Examples);
                HasCandidate = true;
            }
        }
        finally
        {
            if (asked == version)
            {
                IsGenerating = false;
            }
        }
    }

    private bool CanGenerate(HookStyle? style) => !IsGenerating;

    [RelayCommand]
    private async Task UseCandidateAsync()
    {
        if (candidate is { } hook && itemId != 0)
        {
            await SaveAsync(itemId, hook);
        }
    }

    [RelayCommand]
    private void KeepCurrent() => ClearCandidate();

    private async Task SaveAsync(long id, MemoryHook hook)
    {
        int saving = version;
        await notebook.SaveMemoryHookAsync(id, hook);
        HookSaved?.Invoke(this, new SavedHook(id, hook.Hook));
        if (saving == version)
        {
            ClearCandidate();
            ShowHook(hook.Hook, hook.Examples);
        }
    }

    private void ShowHook(string hook, IReadOnlyList<HookExample> examples)
    {
        Hook = hook;
        Replace(Examples, examples);
    }

    private void ClearCandidate()
    {
        candidate = null;
        HasCandidate = false;
        CandidateHook = string.Empty;
        CandidateExamples.Clear();
    }

    private static void Replace(ObservableCollection<HookExample> target, IReadOnlyList<HookExample> examples)
    {
        target.Clear();
        foreach (HookExample example in examples)
        {
            target.Add(example);
        }
    }
}
public sealed record SavedHook(long ItemId, string Hook);