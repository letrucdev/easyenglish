namespace EasyEnglish.Core.Reminders;

// Reminder and weekly-report times as instants, from local times and weekdays (D63, D67).
public static class ReminderSchedule
{
    // A week plus a day covers every weekday pattern, whatever the time of day.
    private const int SearchDays = LocalCalendar.DaysPerWeek + 1;

    // Null when no time is set.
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

    // Null when no time is set.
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

    // This week's report time once it has passed, else last week's (D67).
    public static DateTimeOffset LatestReportAtOrBefore(DateTimeOffset now, TimeZoneInfo zone)
    {
        DateOnly today = LocalCalendar.LocalDate(now, zone);
        DateTimeOffset thisWeek = ReportTime(today, zone);
        return thisWeek <= now ? thisWeek : ReportTime(LocalCalendar.PreviousWeekStart(today), zone);
    }

    private static DateTimeOffset ReportTime(DateOnly dayInWeek, TimeZoneInfo zone) =>
        LocalCalendar.ToInstant(LocalCalendar.WeekDay(dayInWeek, ReminderPlan.ReportDay), ReminderPlan.ReportTime, zone);

    private static IEnumerable<DateTimeOffset> Slots(ReminderPlan plan, DateOnly date, TimeZoneInfo zone) =>
        plan.Days.Contains(date.DayOfWeek)
            ? plan.Times.Select(t => LocalCalendar.ToInstant(date, t, zone))
            : [];
}