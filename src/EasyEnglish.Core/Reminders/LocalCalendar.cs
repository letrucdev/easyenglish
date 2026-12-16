namespace EasyEnglish.Core.Reminders;

// Local wall-clock dates and times turned into instants, for reminder times and ISO weeks (Monday first).
public static class LocalCalendar
{
    private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

    public static DateOnly LocalDate(DateTimeOffset instant, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
    }

    // A time skipped by a daylight-saving change moves to the first valid minute after it.
    public static DateTimeOffset ToInstant(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        DateTime local = date.ToDateTime(time, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(local))
        {
            local += OneMinute;
        }

        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    public static DateOnly WeekStart(DateOnly date)
    {
        int sinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-sinceMonday);
    }
}