namespace EasyEnglish.Core.Reminders;

// What the learner chose in Settings > Reminders (D62, D63).
public sealed record ReminderPlan(bool Enabled, IReadOnlyList<TimeOnly> Times, IReadOnlyCollection<DayOfWeek> Days, bool WeeklyReport)
{
    public const int MaxTimes = 6;

    // D64: an ignored reminder is sent once more after this delay.
    public static readonly TimeSpan RepeatAfter = TimeSpan.FromMinutes(30);

    // D64: a reminder time missed while the computer was asleep or off is still sent within this time.
    public static readonly TimeSpan MissedGrace = TimeSpan.FromHours(1);

    // D67: the weekly report is due on Sunday at 20:00 local time.
    public const DayOfWeek ReportDay = DayOfWeek.Sunday;

    public static readonly TimeOnly ReportTime = new(20, 0);

    // D66: at most this many reviews inside the notifications of one reminder.
    public const int MaxNotificationReviews = 3;

    public static IReadOnlyList<TimeOnly> DefaultTimes { get; } = [new(12, 30), new(21, 0)];

    public static ReminderPlan Default { get; } = new(true, DefaultTimes, Enum.GetValues<DayOfWeek>(), WeeklyReport: true);
}