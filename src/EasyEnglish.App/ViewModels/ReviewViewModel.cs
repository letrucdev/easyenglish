using System.Data.Common;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Windows.System;

namespace EasyEnglish.App.ViewModels;

public enum ReviewMode
{
    Loading,
    Empty,
    Question,
    Done,
}

// One review session: due items, then new items up to the daily limit (phase 2, Q4); learning steps come back
// within the session. Typed answers are compared and the learner rates themselves (Q5).
public sealed partial class ReviewViewModel(
    ReviewService review,
    NotebookService notebook,
    SpeechService speech,
    SettingsStore settings,
    DueCount dueCount,
    MemoryHookViewModel hook,
    ILogger<ReviewViewModel> logger) : ObservableObject
{
    private readonly List<ReviewQuestion> queue = [];
    private readonly HashSet<long> reviewedItems = [];

    // Hooks kept during this session (D120): an item asked again was built before the hook was saved.
    private readonly Dictionary<long, string> keptHooks = [];
    private readonly Dictionary<ReviewRating, int> ratings = Enum.GetValues<ReviewRating>().ToDictionary(r => r, _ => 0);
    private int position;
    private ReviewQuestion? current;
    private SpokenCheck? spoken;
    private CancellationTokenSource? listening;

    public event EventHandler? QuestionShown;

    public event EventHandler? AnswerRevealed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading), nameof(IsEmpty), nameof(IsQuestion), nameof(IsDone))]
    public partial ReviewMode Mode { get; set; } = ReviewMode.Loading;

    public bool IsLoading => Mode == ReviewMode.Loading;

    public bool IsEmpty => Mode == ReviewMode.Empty;

    public bool IsQuestion => Mode == ReviewMode.Question;

    public bool IsDone => Mode == ReviewMode.Done;

    [ObservableProperty]
    public partial string ProgressText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    // The progress bar counts questions: its maximum is the length of the queue, which grows when a card comes back.
    [ObservableProperty]
    public partial double ProgressMaximum { get; set; } = 1;

    [ObservableProperty]
    public partial string KindText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string QuestionTypeText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Instruction { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Prompt { get; set; } = string.Empty;

    // The term is shown large; a sentence with a blank or a meaning in body text.
    [ObservableProperty]
    public partial bool IsLargePrompt { get; set; }

    // A dictation has no text prompt (D115), so neither prompt line takes room.
    [ObservableProperty]
    public partial bool IsSmallPrompt { get; set; }

    [ObservableProperty]
    public partial string QuestionSentence { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NeedsTypedAnswer { get; set; }

    // D115: a dictation plays the item instead of showing it; a speaking question listens to the learner.
    [ObservableProperty]
    public partial bool IsDictation { get; set; }

    [ObservableProperty]
    public partial bool IsSpeaking { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ListenCommand))]
    public partial bool IsListening { get; set; }

    // What Windows heard, or why it could not listen.
    [ObservableProperty]
    public partial string HeardText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NeedsMicrophoneSettings { get; set; }

    [ObservableProperty]
    public partial string RevealText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ShortcutHint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TypedAnswer { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAsking))]
    public partial bool IsRevealed { get; set; }

    public bool IsAsking => !IsRevealed;

    [ObservableProperty]
    public partial bool IsLeech { get; set; }

    [ObservableProperty]
    public partial string Verdict { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsVerdictGood { get; set; }

    public IReadOnlyList<DiffSegment> DiffSegments { get; private set; } = [];

    [ObservableProperty]
    public partial string ExpectedAnswer { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AnswerTerm { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AnswerMeaning { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AnswerSentence { get; set; } = string.Empty;

    public MemoryHookViewModel Hook { get; } = hook;

    [ObservableProperty]
    public partial bool CanSpeak { get; set; }

    [ObservableProperty]
    public partial string AgainInterval { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string HardInterval { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string GoodInterval { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EasyInterval { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSaving { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EmptyDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsNotebookEmpty { get; set; }

    [ObservableProperty]
    public partial string NextReviewText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SummaryText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AgainCount { get; set; } = "0";

    [ObservableProperty]
    public partial string HardCount { get; set; } = "0";

    [ObservableProperty]
    public partial string GoodCount { get; set; } = "0";

    [ObservableProperty]
    public partial string EasyCount { get; set; } = "0";

    [ObservableProperty]
    public partial bool HasMoreToReview { get; set; }

    [RelayCommand]
    public async Task StartAsync()
    {
        Mode = ReviewMode.Loading;
        Hook.HookSaved -= OnHookSaved;
        Hook.HookSaved += OnHookSaved;
        keptHooks.Clear();
        queue.Clear();
        reviewedItems.Clear();
        foreach (ReviewRating rating in ratings.Keys)
        {
            ratings[rating] = 0;
        }

        position = 0;
        queue.AddRange(await review.BuildQueueAsync());
        if (queue.Count == 0)
        {
            IsNotebookEmpty = await notebook.CountAsync() == 0;
            EmptyTitle = IsNotebookEmpty ? Texts.ReviewEmptyNotebook : Texts.ReviewNothingDue;
            NextReviewText = await NextReviewTextAsync();
            // One sentence a line, so the centred text never leaves a lone word on its last line.
            EmptyDescription = IsNotebookEmpty ? Texts.ReviewEmptyNotebookHint : Texts.Lines(Texts.ReviewNothingDueHint, NextReviewText);
            Mode = ReviewMode.Empty;
            return;
        }

        ShowCurrent();
    }

    // Space or Enter: show the answer of a recall question, or check a typed one.
    [RelayCommand]
    public void Reveal()
    {
        if (current is null || IsRevealed || Mode != ReviewMode.Question)
        {
            return;
        }

        if (current.NeedsTypedAnswer)
        {
            ShowCheck(AnswerChecker.Check(current.ExpectedAnswer, TypedAnswer, current.IgnoresPunctuation));
        }
        else if (spoken is not null)
        {
            ShowCheck(spoken.Check);
        }

        listening?.Cancel();
        IsRevealed = true;
        AnswerRevealed?.Invoke(this, EventArgs.Empty);
    }

    // "Nghe chậm" in a dictation; "Nghe lại" and the answer's speaker button use SpeakCommand.
    [RelayCommand]
    private Task SpeakSlowlyAsync() => PlayAsync(slowly: true);

    [RelayCommand(CanExecute = nameof(CanListen))]
    private async Task ListenAsync()
    {
        if (current is null)
        {
            return;
        }

        ReviewQuestion asked = current;
        using CancellationTokenSource cancel = new();
        listening = cancel;
        spoken = null;
        IsListening = true;
        HeardText = Texts.ListeningText;
        NeedsMicrophoneSettings = false;
        ListenResult result;
        try
        {
            result = await PronunciationListener.ListenAsync(asked.ExpectedAnswer, logger, cancel.Token);
        }
        catch (OperationCanceledException)
        {
            // The answer was shown or the question changed while Windows was listening.
            ClearHeard(asked);
            return;
        }
        finally
        {
            listening = null;
            IsListening = false;
        }

        // The learner may have moved on, or shown the answer, while Windows was listening.
        if (!ReferenceEquals(asked, current) || IsRevealed)
        {
            ClearHeard(asked);
            return;
        }

        spoken = result.Status == ListenStatus.Heard ? SpokenAnswerChecker.Check(asked.ExpectedAnswer, result.Heard) : null;
        HeardText = spoken is null ? Texts.ListenProblem(result.Status) : Texts.Heard(spoken.Heard, result.Confident);
        NeedsMicrophoneSettings = result.Status == ListenStatus.MicrophoneDenied;
    }

    private void OnHookSaved(object? sender, SavedHook saved) => keptHooks[saved.ItemId] = saved.Hook;

    private bool CanListen() => !IsListening;

    // Only the question that was listening clears its line; a newer question may already be listening itself.
    private void ClearHeard(ReviewQuestion asked)
    {
        if (ReferenceEquals(asked, current))
        {
            HeardText = string.Empty;
        }
    }

    [RelayCommand]
    private static async Task OpenMicrophoneSettingsAsync() => await Launcher.LaunchUriAsync(SystemSettings.Microphone);

    private void ShowCheck(AnswerCheck check)
    {
        DiffSegments = check.Segments;
        ExpectedAnswer = current?.ExpectedAnswer ?? string.Empty;
        IsVerdictGood = check.IsExact;
        Verdict = Texts.Verdict(check);
        OnPropertyChanged(nameof(DiffSegments));
    }

    [RelayCommand]
    public async Task RateAsync(ReviewRating rating)
    {
        if (current is null || !IsRevealed || IsSaving)
        {
            return;
        }

        IsSaving = true;
        ErrorMessage = string.Empty;
        try
        {
            // Null: the item was deleted, or the card was answered or looked up meanwhile (D89), so it is skipped.
            if (await review.AnswerAsync(current.ItemId, rating, current.Type, current.Reps) is AnswerResult result)
            {
                ratings[rating]++;
                reviewedItems.Add(current.ItemId);
                if (result.AskAgain is not null)
                {
                    queue.Add(result.AskAgain);
                }
            }

            position++;
        }
        catch (Exception exception) when (exception is DbException or DbUpdateException)
        {
            // The rating was not stored; the question stays so the learner can rate it again.
            ErrorMessage = Texts.RatingFailed;
            return;
        }
        finally
        {
            IsSaving = false;
        }

        await dueCount.RefreshAsync();
        if (position < queue.Count)
        {
            ShowCurrent();
        }
        else
        {
            await FinishAsync();
        }
    }

    [RelayCommand]
    private Task SpeakAsync() => PlayAsync(slowly: false);

    private async Task PlayAsync(bool slowly)
    {
        if (current is not null && !await speech.SpeakAsync(current.Term, settings.Current.DefaultAccent, slowly))
        {
            ErrorMessage = Texts.MissingVoice;
        }
    }

    private void ShowCurrent()
    {
        listening?.Cancel();
        current = queue[position];
        int remaining = queue.Count - position;
        ProgressText = Texts.ReviewRemaining(remaining);
        ProgressMaximum = queue.Count;
        ProgressValue = position;

        KindText = Texts.Kind(current.Kind);
        QuestionTypeText = Texts.QuestionType(current.Type);
        Instruction = Texts.Instruction(current.Type, current.Kind);
        Prompt = current.Prompt;
        IsLargePrompt = current.Type is QuestionType.Meaning or QuestionType.Speak && current.Kind.HasSingleAnswer();
        IsSmallPrompt = !IsLargePrompt && current.Prompt.Length > 0;
        QuestionSentence = current.Type == QuestionType.Meaning ? current.Sentence ?? string.Empty : string.Empty;
        NeedsTypedAnswer = current.NeedsTypedAnswer;
        IsDictation = current.Type == QuestionType.Dictation;
        IsSpeaking = current.Type == QuestionType.Speak;
        spoken = null;
        HeardText = string.Empty;
        NeedsMicrophoneSettings = false;
        RevealText = current.NeedsTypedAnswer ? Texts.CheckAnswerText : Texts.ShowAnswerText;
        ShortcutHint = current.NeedsTypedAnswer ? Texts.ReviewShortcutTyped : IsSpeaking ? Texts.ReviewShortcutSpoken : Texts.ReviewShortcutRecall;
        TypedAnswer = string.Empty;
        IsLeech = current.IsLeech;

        AnswerTerm = current.Term;
        AnswerMeaning = current.Meaning;
        AnswerSentence = current.Type == QuestionType.Meaning ? string.Empty : current.Sentence ?? string.Empty;
        Hook.Show(current.ItemId, current.Kind, current.Term, current.Meaning, keptHooks.GetValueOrDefault(current.ItemId, current.MemoryHook ?? string.Empty), []);
        CanSpeak = current.Kind.CanBeReadAloud();
        Verdict = string.Empty;
        DiffSegments = [];
        ExpectedAnswer = string.Empty;
        ErrorMessage = string.Empty;

        IReadOnlyDictionary<ReviewRating, TimeSpan> intervals = review.PreviewIntervals(current.Card);
        AgainInterval = Texts.Interval(intervals[ReviewRating.Again]);
        HardInterval = Texts.Interval(intervals[ReviewRating.Hard]);
        GoodInterval = Texts.Interval(intervals[ReviewRating.Good]);
        EasyInterval = Texts.Interval(intervals[ReviewRating.Easy]);

        IsRevealed = false;
        Mode = ReviewMode.Question;
        QuestionShown?.Invoke(this, EventArgs.Empty);

        // A dictation starts by playing the item once.
        if (IsDictation)
        {
            PlayAsync(slowly: false).Forget();
        }
    }

    private async Task FinishAsync()
    {
        current = null;
        SummaryText = Texts.ReviewSummary(reviewedItems.Count);
        AgainCount = ratings[ReviewRating.Again].ToString(System.Globalization.CultureInfo.CurrentCulture);
        HardCount = ratings[ReviewRating.Hard].ToString(System.Globalization.CultureInfo.CurrentCulture);
        GoodCount = ratings[ReviewRating.Good].ToString(System.Globalization.CultureInfo.CurrentCulture);
        EasyCount = ratings[ReviewRating.Easy].ToString(System.Globalization.CultureInfo.CurrentCulture);
        HasMoreToReview = (await review.GetCountsAsync()).Total > 0;
        NextReviewText = await NextReviewTextAsync();
        ProgressValue = ProgressMaximum;
        Mode = ReviewMode.Done;
    }

    private async Task<string> NextReviewTextAsync() =>
        await review.GetNextDueAsync() is DateTimeOffset next ? Texts.NextReviewAt(next) : string.Empty;
}