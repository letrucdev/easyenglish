namespace EasyEnglish.Core.Reminders;

// Reminder and weekly-report times as instants, from local times and weekdays (D63, D67).
public static class ReminderSchedule
{
    // A week plus a day covers every weekday pattern, whatever the time of day.
    private const int SearchDays = 8;

    // The latest reminder time at or before now, or null when none is set.
    public static DateTimeOffset? LatestAtOrBefore(ReminderPlan plan, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(plan);
        DateOnly today = LocalCalendar.LocalDate(now, zone);
        for (int back = 0; back < SearchDays; back++)
        {
            DateTimeOffset? found = Slots(plan, today.AddDays(-back), zone).Where(s => s <= now).Select(s => (DateTimeOffset?)s).Max();
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    // The first reminder time after the given instant, or null when none is set.
    public static DateTimeOffset? NextAfter(ReminderPlan plan, DateTimeOffset after, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(plan);
        DateOnly today = LocalCalendar.LocalDate(after, zone);
        for (int ahead = 0; ahead < SearchDays; ahead++)
        {
            DateTimeOffset? found = Slots(plan, today.AddDays(ahead), zone).Where(s => s > after).Select(s => (DateTimeOffset?)s).Min();
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    // The latest weekly-report time at or before now (this week's Sunday 20:00 once it has passed, else last week's).
    public static DateTimeOffset LatestReportAtOrBefore(DateTimeOffset now, TimeZoneInfo zone)
    {
        DateOnly sunday = LocalCalendar.WeekStart(LocalCalendar.LocalDate(now, zone)).AddDays(6);
        DateTimeOffset thisWeek = LocalCalendar.ToInstant(sunday, ReminderPlan.ReportTime, zone);
        return thisWeek <= now ? thisWeek : LocalCalendar.ToInstant(sunday.AddDays(-7), ReminderPlan.ReportTime, zone);
    }

    private static IEnumerable<DateTimeOffset> Slots(ReminderPlan plan, DateOnly date, TimeZoneInfo zone) =>
        plan.Days.Contains(date.DayOfWeek)
            ? plan.Times.Select(t => LocalCalendar.ToInstant(date, t, zone))
            : [];
}