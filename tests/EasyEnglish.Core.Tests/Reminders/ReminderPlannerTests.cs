using EasyEnglish.Core.Reminders;

using static EasyEnglish.Core.Tests.Reminders.ReminderScheduleTests;

namespace EasyEnglish.Core.Tests.Reminders;

[TestClass]
public sealed class ReminderPlannerTests
{
    private static readonly DateTimeOffset Noon = Local(2026, 12, 16, 12, 30);
    private static readonly ReminderPlan NoReport = ReminderPlan.Default with { WeeklyReport = false };

    [TestMethod]
    public async Task DecideAsync_ReminderTimePassedAndItemsDue_SendsAReminder()
    {
        FakeFacts facts = new() { Due = 3 };
        ReminderState before = HandledUpTo(Local(2026, 12, 15, 21, 0));

        ReminderDecision decision = await DecideAsync(NoReport, before, Noon.AddMinutes(1), facts);

        Assert.AreEqual(ReminderAction.SendReminder, decision.Action);
        Assert.AreEqual(Noon, decision.State.HandledSlot);
        Assert.AreEqual(Noon.AddMinutes(1), decision.State.SentAt);
        Assert.IsFalse(decision.State.RepeatDecided);
    }

    [TestMethod]
    public async Task DecideAsync_ReminderAlreadyHandled_DoesNothing()
    {
        ReminderDecision decision = await DecideAsync(NoReport, HandledUpTo(Noon), Noon.AddMinutes(5), new FakeFacts { Due = 3 });

        Assert.AreEqual(ReminderAction.None, decision.Action);
    }

    [TestMethod]
    public async Task DecideAsync_NothingDue_SkipsTheReminderTime()
    {
        ReminderDecision decision = await DecideAsync(NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon, new FakeFacts { Due = 0 });

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.AreEqual(Noon, decision.State.HandledSlot);
    }

    [TestMethod]
    public async Task DecideAsync_MissedByMoreThanAnHour_IsNotSent()
    {
        ReminderDecision decision = await DecideAsync(
            NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon.AddMinutes(61), new FakeFacts { Due = 3 });

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.AreEqual(Noon, decision.State.HandledSlot);
    }

    [TestMethod]
    public async Task DecideAsync_MissedWithinTheHour_IsSentOnReturn()
    {
        ReminderDecision decision = await DecideAsync(
            NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon.AddMinutes(59), new FakeFacts { Due = 3 });

        Assert.AreEqual(ReminderAction.SendReminder, decision.Action);
    }

    [TestMethod]
    public async Task DecideAsync_Busy_HoldsTheReminderAndSendsItWhenFreeEvenHoursLater()
    {
        FakeFacts facts = new() { Due = 3, Busy = true };
        ReminderDecision held = await DecideAsync(NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon, facts);
        Assert.AreEqual(ReminderAction.None, held.Action);
        Assert.AreEqual(Noon, held.State.HeldSlot);

        facts.Busy = false;
        ReminderDecision sent = await DecideAsync(NoReport, held.State, Noon.AddHours(3), facts);

        Assert.AreEqual(ReminderAction.SendReminder, sent.Action);
        Assert.IsNull(sent.State.HeldSlot);
    }

    [TestMethod]
    public async Task DecideAsync_HeldUntilTheNextReminderTime_SendsOnlyTheNextOne()
    {
        FakeFacts facts = new() { Due = 3, Busy = true };
        ReminderDecision held = await DecideAsync(NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon, facts);
        DateTimeOffset evening = Local(2026, 12, 16, 21, 0);

        facts.Busy = false;
        ReminderDecision sent = await DecideAsync(NoReport, held.State, evening, facts);

        Assert.AreEqual(ReminderAction.SendReminder, sent.Action);
        Assert.AreEqual(evening, sent.State.HandledSlot);
    }

    [TestMethod]
    public async Task DecideAsync_IgnoredFor30Minutes_RepeatsOnce()
    {
        FakeFacts facts = new() { Due = 3, StillShown = true };
        ReminderState sent = HandledUpTo(Noon) with { SentAt = Noon, RepeatDecided = false };

        ReminderDecision repeat = await DecideAsync(NoReport, sent, Noon.AddMinutes(30), facts);
        ReminderDecision after = await DecideAsync(NoReport, repeat.State, Noon.AddMinutes(90), facts);

        Assert.AreEqual(ReminderAction.SendRepeat, repeat.Action);
        Assert.AreEqual(ReminderAction.None, after.Action);
    }

    [TestMethod]
    public async Task DecideAsync_Before30Minutes_DoesNotRepeat()
    {
        ReminderState sent = HandledUpTo(Noon) with { SentAt = Noon, RepeatDecided = false };

        ReminderDecision decision = await DecideAsync(NoReport, sent, Noon.AddMinutes(29), new FakeFacts { Due = 3, StillShown = true });

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.IsFalse(decision.State.RepeatDecided);
    }

    [TestMethod]
    public async Task DecideAsync_Dismissed_DoesNotRepeat()
    {
        ReminderState sent = HandledUpTo(Noon) with { SentAt = Noon, RepeatDecided = false };

        ReminderDecision decision = await DecideAsync(NoReport, sent, Noon.AddMinutes(30), new FakeFacts { Due = 3, StillShown = false });

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.IsTrue(decision.State.RepeatDecided);
    }

    [TestMethod]
    public async Task DecideAsync_AnswerShownInTheNotification_DoesNotRepeat()
    {
        ReminderState sent = HandledUpTo(Noon) with { SentAt = Noon, RepeatDecided = false, AnsweredAt = Noon.AddMinutes(10) };

        ReminderDecision decision = await DecideAsync(NoReport, sent, Noon.AddMinutes(30), new FakeFacts { Due = 3, StillShown = true });

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.IsTrue(decision.State.RepeatDecided);
    }

    [TestMethod]
    public async Task DecideAsync_ReviewedSinceTheReminder_DoesNotRepeat()
    {
        ReminderState sent = HandledUpTo(Noon) with { SentAt = Noon, RepeatDecided = false };
        FakeFacts facts = new() { Due = 3, StillShown = true, ReviewedSince = Noon.AddMinutes(5) };

        ReminderDecision decision = await DecideAsync(NoReport, sent, Noon.AddMinutes(30), facts);

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.IsTrue(decision.State.RepeatDecided);
    }

    [TestMethod]
    public async Task DecideAsync_RemindersOff_SendsNoReminder()
    {
        ReminderPlan off = NoReport with { Enabled = false };

        ReminderDecision decision = await DecideAsync(off, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon, new FakeFacts { Due = 3 });

        Assert.AreEqual(ReminderAction.None, decision.Action);
    }

    [TestMethod]
    public async Task DecideAsync_SundayEveningWithActivity_SendsTheWeeklyReportOnce()
    {
        ReminderPlan reportOnly = ReminderPlan.Default with { Enabled = false };
        FakeFacts facts = new() { Activity = true };
        DateTimeOffset sunday = Local(2026, 12, 20, 20, 5);

        ReminderDecision report = await DecideAsync(reportOnly, new ReminderState { ReportedWeek = new DateOnly(2026, 12, 7) }, sunday, facts);
        ReminderDecision again = await DecideAsync(reportOnly, report.State, sunday.AddHours(1), facts);

        Assert.AreEqual(ReminderAction.SendWeeklyReport, report.Action);
        Assert.AreEqual(new DateOnly(2026, 12, 14), report.ReportWeek);
        Assert.AreEqual(ReminderAction.None, again.Action);
    }

    [TestMethod]
    public async Task DecideAsync_ReportMissedOnSunday_IsSentLaterThatWeek()
    {
        ReminderPlan reportOnly = ReminderPlan.Default with { Enabled = false };

        ReminderDecision report = await DecideAsync(
            reportOnly, new ReminderState { ReportedWeek = new DateOnly(2026, 12, 7) }, Local(2026, 12, 22, 9, 0), new FakeFacts { Activity = true });

        Assert.AreEqual(ReminderAction.SendWeeklyReport, report.Action);
        Assert.AreEqual(new DateOnly(2026, 12, 14), report.ReportWeek);
    }

    [TestMethod]
    public async Task DecideAsync_WeekWithoutActivity_SendsNoReport()
    {
        ReminderPlan reportOnly = ReminderPlan.Default with { Enabled = false };

        ReminderDecision decision = await DecideAsync(reportOnly, new ReminderState(), Local(2026, 12, 20, 20, 5), new FakeFacts { Activity = false });

        Assert.AreEqual(ReminderAction.None, decision.Action);
        Assert.AreEqual(new DateOnly(2026, 12, 14), decision.State.ReportedWeek);
    }

    [TestMethod]
    public void SkipNewPast_TimeAddedEarlierToday_IsMarkedAsHandled()
    {
        ReminderPlan eveningOnly = NoReport with { Times = [new TimeOnly(21, 0)] };

        ReminderState skipped = ReminderPlanner.SkipNewPast(
            eveningOnly, NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon.AddMinutes(20), Hanoi);

        Assert.AreEqual(Noon, skipped.HandledSlot);
    }

    [TestMethod]
    public void SkipNewPast_RemindersTurnedOn_SkipsTheTimeThatAlreadyPassed()
    {
        ReminderPlan off = NoReport with { Enabled = false };

        ReminderState skipped = ReminderPlanner.SkipNewPast(
            off, NoReport, HandledUpTo(Local(2026, 12, 15, 21, 0)), Noon.AddMinutes(30), Hanoi);

        Assert.AreEqual(Noon, skipped.HandledSlot);
    }

    [TestMethod]
    public void SkipNewPast_UnrelatedChange_KeepsAHeldReminder()
    {
        ReminderState held = HandledUpTo(Local(2026, 12, 15, 21, 0)) with { HeldSlot = Noon };
        ReminderPlan reportOn = NoReport with { WeeklyReport = true };

        ReminderState after = ReminderPlanner.SkipNewPast(NoReport, reportOn, held, Noon.AddHours(1), Hanoi);

        Assert.AreEqual(held, after);
    }

    private static Task<ReminderDecision> DecideAsync(ReminderPlan plan, ReminderState state, DateTimeOffset now, FakeFacts facts) =>
        ReminderPlanner.DecideAsync(plan, state, now, Hanoi, facts);

    private static ReminderState HandledUpTo(DateTimeOffset slot) => new() { HandledSlot = slot, RepeatDecided = true };

    private sealed class FakeFacts : IReminderFacts
    {
        public int Due { get; set; }

        public bool Busy { get; set; }

        public bool StillShown { get; set; }

        public DateTimeOffset? ReviewedSince { get; set; }

        public bool Activity { get; set; }

        public Task<bool> HasDueAsync() => Task.FromResult(Due > 0);

        public bool IsBusy() => Busy;

        public Task<bool> IsReminderStillShownAsync() => Task.FromResult(StillShown);

        public Task<bool> HasReviewedSinceAsync(DateTimeOffset since) => Task.FromResult(ReviewedSince >= since);

        public Task<bool> HasActivityInWeekAsync(DateOnly weekStart) => Task.FromResult(Activity);
    }
}