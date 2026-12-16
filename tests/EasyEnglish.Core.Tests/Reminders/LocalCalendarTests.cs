using EasyEnglish.Core.Reminders;

namespace EasyEnglish.Core.Tests.Reminders;

[TestClass]
public sealed class LocalCalendarTests
{
    // Like Chile or Cuba: clocks jump from 00:00 to 01:00 on the first Sunday of September, so that day has no midnight.
    private static readonly TimeZoneInfo MidnightChange = TimeZoneInfo.CreateCustomTimeZone(
        "Test/MidnightChange",
        TimeSpan.FromHours(-4),
        "Midnight change",
        "Standard",
        "Daylight",
        [
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                DateTime.MinValue.Date,
                DateTime.MaxValue.Date,
                TimeSpan.FromHours(1),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 0, 0, 0), 9, 1, DayOfWeek.Sunday),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 0, 0, 0), 4, 1, DayOfWeek.Sunday)),
        ]);

    [TestMethod]
    public void StartOfDay_DayWithoutMidnight_StartsAtTheFirstValidMinute()
    {
        DateTimeOffset noon = new(2026, 9, 6, 12, 0, 0, TimeSpan.FromHours(-3));

        DateTimeOffset start = LocalCalendar.StartOfDay(noon, MidnightChange);

        Assert.AreEqual(new DateTimeOffset(2026, 9, 6, 1, 0, 0, TimeSpan.FromHours(-3)), start);
    }

    [TestMethod]
    [DataRow(2026, 12, 31, 2026, 12, 28)]
    [DataRow(2027, 1, 3, 2026, 12, 28)]
    [DataRow(2027, 1, 4, 2027, 1, 4)]
    public void WeekStart_AcrossTheYearEnd_IsTheIsoMonday(int year, int month, int day, int mondayYear, int mondayMonth, int mondayDay) =>
        Assert.AreEqual(new DateOnly(mondayYear, mondayMonth, mondayDay), LocalCalendar.WeekStart(new DateOnly(year, month, day)));

    [TestMethod]
    public void NextAndPreviousWeekStart_FromAWednesday_AreTheNeighbouringMondays()
    {
        DateOnly wednesday = new(2026, 12, 16);

        Assert.AreEqual(new DateOnly(2026, 12, 21), LocalCalendar.NextWeekStart(wednesday));
        Assert.AreEqual(new DateOnly(2026, 12, 7), LocalCalendar.PreviousWeekStart(wednesday));
    }
}