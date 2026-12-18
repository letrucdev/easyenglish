using System.Globalization;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Pages;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Reminders;
using EasyEnglish.Core.Review;

using Microsoft.Extensions.Logging;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace EasyEnglish.App.Notifications;

public enum NotificationAction
{
    Answer,
    Rate,
    OpenReview,
    OpenHome,
}

// Reminders that carry their own review (D24, D66): a question, then its answer with the four ratings, up to
// ReminderPlan.MaxNotificationReviews items, then a closing line. Every step replaces the previous one (same tag and
// group). The buttons carry everything needed, so a click works even after the app was restarted.
public sealed partial class ReviewNotifications(
    ReviewService review,
    WeeklyReportService reports,
    ReminderStateStore reminderState,
    DueCount dueCount,
    TimeProvider clock,
    ILogger<ReviewNotifications> logger)
{
    private const string ReviewTag = "review";
    private const string ReportTag = "weekly";
    private const string Group = "reminders";
    private const string AnswerInput = "answer";

    private const string ActionKey = "a";
    private const string ItemKey = "item";
    private const string TypeKey = "type";
    private const string DoneKey = "done";
    private const string RatingKey = "rating";
    private const string RepsKey = "reps";

    // A reminder left in Notification Center is stale by the next day (D85).
    private static readonly TimeSpan ReminderLifetime = TimeSpan.FromHours(12);

    public static bool IsEnabled => NotificationActivation.IsRegistered && AppNotificationManager.Default.Setting == AppNotificationSetting.Enabled;

    // The first reminder uses the default scenario, so Windows' own Do not disturb keeps it quiet (D65).
    public async Task<bool> ShowReminderAsync(bool repeat)
    {
        ReviewQuestion? first = await review.GetNotificationQuestionAsync(answered: 0);
        if (first is null)
        {
            return false;
        }

        int due = (await review.GetCountsAsync()).Due;
        string header = repeat ? Texts.NotifyRepeatHeader(due) : Texts.NotifyReminderHeader(due);
        Show(QuestionBuilder(first, header, done: 0).SetDuration(AppNotificationDuration.Long), ReviewTag, followUp: false);
        return true;
    }

    // "Send a test reminder" (D62): the real reminder when something is due, otherwise a line saying so.
    public async Task ShowTestAsync()
    {
        if (!await ShowReminderAsync(repeat: false))
        {
            Show(new AppNotificationBuilder().AddText(Texts.NotifyTestTitle).AddText(Texts.NotifyTestNothingDue), ReviewTag, followUp: false);
        }
    }

    public async Task ShowWeeklyReportAsync(DateOnly week)
    {
        WeeklyReport report = await reports.GetAsync(week);
        AppNotificationBuilder builder = new AppNotificationBuilder()
            .AddArgument(ActionKey, nameof(NotificationAction.OpenHome))
            .AddText(Texts.NotifyWeeklyTitle(report.WeekStart, report.ItemsLearned, report.Reviews))
            .AddText(Texts.WeeklyRetentionAndDays(report.Retention, report.DaysStudied));
        if (report.MostForgotten.Count > 0)
        {
            builder.AddText(Texts.NotifyWeeklyForgotten(report.MostForgotten));
        }

        builder.AddButton(new AppNotificationButton(Texts.NotifyWeeklyOpen).AddArgument(ActionKey, nameof(NotificationAction.OpenHome)));
        Show(builder, ReportTag, followUp: false);
    }

    // D64: a reminder still in Notification Center was neither answered nor dismissed.
    public static async Task<bool> IsReminderStillShownAsync()
    {
        if (!NotificationActivation.IsRegistered)
        {
            return false;
        }

        IList<AppNotification> shown = await AppNotificationManager.Default.GetAllAsync();
        return shown.Any(n => n.Tag == ReviewTag && n.Group == Group);
    }

    public async Task HandleAsync(NotificationClick click)
    {
        ArgumentNullException.ThrowIfNull(click);
        try
        {
            switch (ReadAction(click))
            {
                case NotificationAction.Answer:
                    await ShowAnswerAsync(click);
                    break;
                case NotificationAction.Rate:
                    await RateAsync(click);
                    break;
                case NotificationAction.OpenReview:
                    await RemoveReminderAsync();
                    App.ShowMainWindow(typeof(ReviewPage));
                    break;
                default:
                    App.ShowMainWindow(typeof(HomePage));
                    break;
            }
        }
#pragma warning disable CA1031 // A click handler must never end the tray app; the failure is logged.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogClickFailed(logger, ex);
        }
    }

    private async Task ShowAnswerAsync(NotificationClick click)
    {
        if (!TryReadStep(click, out long itemId, out QuestionType type, out int done))
        {
            return;
        }

        // D84: the learner is busy with this reminder, so its 30-minute repeat must not replace the answer.
        DateTimeOffset now = clock.GetUtcNow();
        reminderState.Update(state => state with { AnsweredAt = now });

        ReviewQuestion? question = await review.GetDueQuestionAsync(itemId, type);
        if (question is null)
        {
            await ShowNextAsync(done);
            return;
        }

        // Three text lines at most: the answer, one detail, and when each rating brings the item back. The rating
        // buttons carry only their word, so four of them fit one row without being cut off.
        AppNotificationBuilder builder = new AppNotificationBuilder().AddArgument(ActionKey, nameof(NotificationAction.OpenReview));
        string answer = Texts.NotifyTermMeaning(question.Term, question.Meaning);
        string? detail;
        if (question.NeedsTypedAnswer)
        {
            string typed = click.UserInput.GetValueOrDefault(AnswerInput) ?? string.Empty;
            AnswerCheck check = AnswerChecker.Check(question.ExpectedAnswer, typed);
            builder.AddText(Texts.Sentences(Texts.Verdict(check), answer));
            detail = check.IsExact ? question.Sentence : Texts.NotifyYouTyped(typed);
        }
        else
        {
            builder.AddText(answer);
            detail = question.MemoryHook ?? question.Sentence;
        }

        if (!string.IsNullOrWhiteSpace(detail))
        {
            builder.AddText(detail);
        }

        IReadOnlyDictionary<ReviewRating, TimeSpan> intervals = review.PreviewIntervals(question.Card);
        builder.AddText(Texts.NotifyIntervals(intervals));
        foreach (ReviewRating rating in Enum.GetValues<ReviewRating>())
        {
            builder.AddButton(new AppNotificationButton(Texts.RatingWord(rating))
                .AddArgument(ActionKey, nameof(NotificationAction.Rate))
                .AddArgument(ItemKey, Invariant(question.ItemId))
                .AddArgument(TypeKey, type.ToString())
                .AddArgument(DoneKey, Invariant(done))
                .AddArgument(RatingKey, rating.ToString())
                .AddArgument(RepsKey, Invariant(question.Reps)));
        }

        // A fifth button would squeeze the ratings; "Continue in app" goes to the "..." menu (clicking the body opens
        // the app too).
        builder.AddButton(OpenAppButton().SetContextMenuPlacement());
        Show(builder, ReviewTag, followUp: true);
    }

    private async Task RateAsync(NotificationClick click)
    {
        if (!TryReadStep(click, out long itemId, out QuestionType type, out int done)
            || !TryParseDefined(click.Get(RatingKey), out ReviewRating rating)
            || !int.TryParse(click.Get(RepsKey), NumberStyles.None, CultureInfo.InvariantCulture, out int reps))
        {
            return;
        }

        // Deleted, or already answered since this notification was shown (a second click, or the app): the first
        // rating counts and this one is ignored (D89).
        if (await review.AnswerAsync(itemId, rating, type, reps) is not null)
        {
            await dueCount.RefreshAsync();
        }

        await ShowNextAsync(done + 1);
    }

    private static NotificationAction? ReadAction(NotificationClick click) =>
        TryParseDefined(click.Get(ActionKey), out NotificationAction action) ? action : null;

    // Buttons from an older version of the app, or tampered arguments, are ignored.
    private static bool TryReadStep(NotificationClick click, out long itemId, out QuestionType type, out int done)
    {
        type = default;
        done = 0;
        return long.TryParse(click.Get(ItemKey), NumberStyles.None, CultureInfo.InvariantCulture, out itemId)
            && TryParseDefined(click.Get(TypeKey), out type)
            && type != QuestionType.Lookup
            && int.TryParse(click.Get(DoneKey), NumberStyles.None, CultureInfo.InvariantCulture, out done);
    }

    // Enum.TryParse also accepts numbers outside the enum, such as "9"; only named members are taken.
    private static bool TryParseDefined<TEnum>(string? text, out TEnum value)
        where TEnum : struct, Enum =>
        Enum.TryParse(text, out value) && Enum.IsDefined(value);

    private async Task ShowNextAsync(int done)
    {
        int due = (await review.GetCountsAsync()).Due;
        ReviewQuestion? next = await review.GetNotificationQuestionAsync(done);
        if (next is not null)
        {
            Show(QuestionBuilder(next, Texts.NotifyProgressHeader(done + 1, due), done), ReviewTag, followUp: true);
            return;
        }

        AppNotificationBuilder closing = new AppNotificationBuilder().AddText(Texts.NotifyDoneTitle(done));
        if (due > 0)
        {
            closing.AddText(Texts.NotifyMoreDue(due));
            closing.AddButton(OpenAppButton());
        }
        else
        {
            closing.AddText(Texts.NotifyAllDone);
        }

        Show(closing, ReviewTag, followUp: false, muted: true);
    }

    private static AppNotificationBuilder QuestionBuilder(ReviewQuestion question, string header, int done)
    {
        AppNotificationBuilder builder = new AppNotificationBuilder()
            .AddArgument(ActionKey, nameof(NotificationAction.OpenReview))
            .AddText(header);
        AppNotificationButton answer = new AppNotificationButton(question.NeedsTypedAnswer ? Texts.NotifyCheck : Texts.NotifyShowAnswer)
            .AddArgument(ActionKey, nameof(NotificationAction.Answer))
            .AddArgument(ItemKey, Invariant(question.ItemId))
            .AddArgument(TypeKey, question.Type.ToString())
            .AddArgument(DoneKey, Invariant(done));

        if (question.NeedsTypedAnswer)
        {
            builder.AddText(Texts.Instruction(question.Type, question.Kind));
            builder.AddText(question.Prompt);
            builder.AddTextBox(AnswerInput, Texts.NotifyAnswerPlaceholder, string.Empty);
            answer.SetInputId(AnswerInput);
        }
        else
        {
            builder.AddText(question.Prompt);
            if (question.Sentence is { Length: > 0 } sentence && sentence != question.Prompt)
            {
                builder.AddText(sentence);
            }
        }

        return builder.AddButton(answer).AddButton(OpenAppButton());
    }

    private static AppNotificationButton OpenAppButton() =>
        new AppNotificationButton(Texts.NotifyOpenApp).AddArgument(ActionKey, nameof(NotificationAction.OpenReview));

    // Steps that follow a click stay on screen until acted on (Reminder scenario) and make no sound; they only
    // follow the learner's own click, so they never break into a quiet time.
    private void Show(AppNotificationBuilder builder, string tag, bool followUp, bool muted = false)
    {
        if (!IsEnabled)
        {
            return;
        }

        builder.SetTag(tag).SetGroup(Group);
        if (followUp)
        {
            builder.SetScenario(AppNotificationScenario.Reminder);
        }

        if (followUp || muted)
        {
            builder.MuteAudio();
        }

        AppNotification notification = builder.BuildNotification();
        if (tag == ReviewTag)
        {
            notification.Expiration = clock.GetUtcNow() + ReminderLifetime;
        }

        try
        {
            AppNotificationManager.Default.Show(notification);
        }
#pragma warning disable CA1031 // CsWinRT maps failures to several exception types; a lost notification must not end the app.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogShowFailed(logger, ex);
        }
    }

    private static async Task RemoveReminderAsync()
    {
        if (NotificationActivation.IsRegistered)
        {
            await AppNotificationManager.Default.RemoveByTagAndGroupAsync(ReviewTag, Group);
        }
    }

    private static string Invariant(long value) => value.ToString(CultureInfo.InvariantCulture);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not show a notification")]
    private static partial void LogShowFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not handle a notification click")]
    private static partial void LogClickFailed(ILogger logger, Exception exception);
}