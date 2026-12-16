using EasyEnglish.Core.Reminders;

namespace EasyEnglish.Core.Tests.Reminders;

[TestClass]
public sealed class ReminderScheduleTests
{
    // Vietnam, UTC+7 with no daylight saving: the learner's own zone.
    internal static readonly TimeZoneInfo Hanoi = TimeZoneInfo.CreateCustomTimeZone("Test/Hanoi", TimeSpan.FromHours(7), "Hanoi", "Hanoi");

    private static readonly ReminderPlan Weekdays = ReminderPlan.Default with
    {
        Days = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
    };

    [TestMethod]
    public void LatestAtOrBefore_BetweenTwoTimes_ReturnsTheEarlierTimeToday()
    {
        // Wednesday 2026-12-16 15:00 local.
        DateTimeOffset now = Local(2026, 12, 16, 15, 0);

        Assert.AreEqual(Local(2026, 12, 16, 12, 30), ReminderSchedule.LatestAtOrBefore(ReminderPlan.Default, now, Hanoi));
    }

    [TestMethod]
    public void LatestAtOrBefore_ExactlyAtATime_ReturnsThatTime()
    {
        DateTimeOffset now = Local(2026, 12, 16, 21, 0);

        Assert.AreEqual(now, ReminderSchedule.LatestAtOrBefore(ReminderPlan.Default, now, Hanoi));
    }

    [TestMethod]
    public void LatestAtOrBefore_OnAnUntickedDay_ReturnsTheLastTimeOfTheLastTickedDay()
    {
        // Sunday 2026-12-20 10:00; Saturday and Sunday are not ticked, so Friday 21:00.
        DateTimeOffset now = Local(2026, 12, 20, 10, 0);

        Assert.AreEqual(Local(2026, 12, 18, 21, 0), ReminderSchedule.LatestAtOrBefore(Weekdays, now, Hanoi));
    }

    [TestMethod]
    public void NextAfter_AfterTheLastTimeOnFriday_ReturnsMondayFirstTime()
    {
        DateTimeOffset now = Local(2026, 12, 18, 21, 0);

        Assert.AreEqual(Local(2026, 12, 21, 12, 30), ReminderSchedule.NextAfter(Weekdays, now, Hanoi));
    }

    [TestMethod]
    public void LatestAtOrBefore_NoTimes_ReturnsNull()
    {
        ReminderPlan empty = ReminderPlan.Default with { Times = [] };

        Assert.IsNull(ReminderSchedule.LatestAtOrBefore(empty, Local(2026, 12, 16, 15, 0), Hanoi));
        Assert.IsNull(ReminderSchedule.NextAfter(empty, Local(2026, 12, 16, 15, 0), Hanoi));
    }

    [TestMethod]
    public void LatestAtOrBefore_NoDays_ReturnsNull()
    {
        ReminderPlan empty = ReminderPlan.Default with { Days = [] };

        Assert.IsNull(ReminderSchedule.LatestAtOrBefore(empty, Local(2026, 12, 16, 15, 0), Hanoi));
    }

    [TestMethod]
    public void ToInstant_TimeSkippedByDaylightSaving_MovesToTheFirstValidMinute()
    {
        // Central Europe skips 02:00-03:00 on 2026-03-29.
        TimeZoneInfo.AdjustmentRule rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 5, DayOfWeek.Sunday));
        TimeZoneInfo berlin = TimeZoneInfo.CreateCustomTimeZone("Test/Berlin", TimeSpan.FromHours(1), "Berlin", "CET", "CEST", [rule]);

        DateTimeOffset instant = LocalCalendar.ToInstant(new DateOnly(2026, 3, 29), new TimeOnly(2, 30), berlin);

        Assert.AreEqual(new DateTimeOffset(2026, 3, 29, 3, 0, 0, TimeSpan.FromHours(2)), instant);
    }

    [TestMethod]
    [DataRow(2026, 12, 14)]
    [DataRow(2026, 12, 16)]
    [DataRow(2026, 12, 20)]
    public void WeekStart_AnyDayOfTheWeek_ReturnsItsMonday(int year, int month, int day) =>
        Assert.AreEqual(new DateOnly(2026, 12, 14), LocalCalendar.WeekStart(new DateOnly(year, month, day)));

    [TestMethod]
    public void LatestReportAtOrBefore_SundayBefore20_ReturnsLastSunday()
    {
        DateTimeOffset now = Local(2026, 12, 20, 19, 59);

        Assert.AreEqual(Local(2026, 12, 13, 20, 0), ReminderSchedule.LatestReportAtOrBefore(now, Hanoi));
    }

    [TestMethod]
    public void LatestReportAtOrBefore_SundayAt20_ReturnsThisSunday()
    {
        DateTimeOffset now = Local(2026, 12, 20, 20, 0);

        Assert.AreEqual(now, ReminderSchedule.LatestReportAtOrBefore(now, Hanoi));
    }

    internal static DateTimeOffset Local(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.FromHours(7));
}