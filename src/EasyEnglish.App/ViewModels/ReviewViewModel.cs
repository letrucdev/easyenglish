using System.Data.Common;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

using Microsoft.EntityFrameworkCore;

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
    DueCount dueCount) : ObservableObject
{
    private readonly List<ReviewQuestion> queue = [];
    private readonly HashSet<long> reviewedItems = [];
    private readonly Dictionary<ReviewRating, int> ratings = Enum.GetValues<ReviewRating>().ToDictionary(r => r, _ => 0);
    private int position;
    private ReviewQuestion? current;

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

    [ObservableProperty]
    public partial string QuestionSentence { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NeedsTypedAnswer { get; set; }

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

    [ObservableProperty]
    public partial string MemoryHook { get; set; } = string.Empty;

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
            EmptyDescription = IsNotebookEmpty ? Texts.ReviewEmptyNotebookHint : $"{Texts.ReviewNothingDueHint}\n{NextReviewText}".TrimEnd();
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
            AnswerCheck check = AnswerChecker.Check(current.ExpectedAnswer, TypedAnswer);
            DiffSegments = check.Segments;
            ExpectedAnswer = current.ExpectedAnswer;
            IsVerdictGood = check.IsExact;
            Verdict = Texts.Verdict(check);
            OnPropertyChanged(nameof(DiffSegments));
        }

        IsRevealed = true;
        AnswerRevealed?.Invoke(this, EventArgs.Empty);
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
            // Null: the item was deleted, or the card answered in a notification meanwhile (D89), so it is skipped.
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
    private async Task SpeakAsync()
    {
        if (current is not null && !await speech.SpeakAsync(current.Term, settings.Current.DefaultAccent))
        {
            ErrorMessage = Texts.MissingVoice;
        }
    }

    private void ShowCurrent()
    {
        current = queue[position];
        int remaining = queue.Count - position;
        ProgressText = Texts.ReviewRemaining(remaining);
        ProgressMaximum = queue.Count;
        ProgressValue = position;

        KindText = Texts.Kind(current.Kind);
        QuestionTypeText = Texts.QuestionType(current.Type);
        Instruction = Texts.Instruction(current.Type, current.Kind);
        Prompt = current.Prompt;
        IsLargePrompt = current.Type == QuestionType.Meaning && current.Kind.HasSingleAnswer();
        QuestionSentence = current.Type == QuestionType.Meaning ? current.Sentence ?? string.Empty : string.Empty;
        NeedsTypedAnswer = current.NeedsTypedAnswer;
        RevealText = current.NeedsTypedAnswer ? Texts.CheckAnswerText : Texts.ShowAnswerText;
        ShortcutHint = current.NeedsTypedAnswer ? Texts.ReviewShortcutTyped : Texts.ReviewShortcutRecall;
        TypedAnswer = string.Empty;
        IsLeech = current.IsLeech;

        AnswerTerm = current.Term;
        AnswerMeaning = current.Meaning;
        AnswerSentence = current.Type == QuestionType.Meaning ? string.Empty : current.Sentence ?? string.Empty;
        MemoryHook = current.MemoryHook ?? string.Empty;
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