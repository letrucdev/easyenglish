using System.Globalization;

namespace EasyEnglish.Core.Reminders;

// Local wall-clock dates and times turned into instants, for reminder times, local days and ISO weeks (Monday first).
public static class LocalCalendar
{
    public const int DaysPerWeek = 7;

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

    public static DateTimeOffset StartOfDay(DateTimeOffset instant, TimeZoneInfo zone) =>
        ToInstant(LocalDate(instant, zone), TimeOnly.MinValue, zone);

    public static DateOnly WeekStart(DateOnly date) => WeekDay(date, DayOfWeek.Monday);

    // The given day of the ISO week that contains date.
    public static DateOnly WeekDay(DateOnly date, DayOfWeek day) =>
        ISOWeek.ToDateOnly(ISOWeek.GetYear(date), ISOWeek.GetWeekOfYear(date), day);

    public static DateOnly NextWeekStart(DateOnly date) => WeekDay(date, DayOfWeek.Sunday).AddDays(1);

    public static DateOnly PreviousWeekStart(DateOnly date) => WeekStart(WeekStart(date).AddDays(-1));
}