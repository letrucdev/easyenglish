namespace EasyEnglish.Core.Reminders;

// What was last sent, kept between runs so a restart neither repeats nor loses a reminder (D68).
public sealed record ReminderState
{
    // The reminder time last dealt with: sent, skipped because nothing was due, or missed.
    public DateTimeOffset? HandledSlot { get; init; }

    // A reminder time held back while the learner was busy (D65).
    public DateTimeOffset? HeldSlot { get; init; }

    // When the last reminder was sent, and whether its single repeat (D64) has been decided.
    public DateTimeOffset? SentAt { get; init; }

    public bool RepeatDecided { get; init; }

    // D84: when the learner last opened an answer in a notification; the reminder then counts as answered.
    public DateTimeOffset? AnsweredAt { get; init; }

    // Monday of the last week whose report was dealt with (D67).
    public DateOnly? ReportedWeek { get; init; }
}

// What the planner asks about the world; each is read only when a decision needs it.
public interface IReminderFacts
{
    Task<int> DueCountAsync();

    // D65: full screen, a game, a presentation, a locked screen or a Focus session.
    bool IsBusy();

    // D64: the reminder is still in Notification Center, so it was neither answered nor dismissed.
    Task<bool> IsReminderStillShownAsync();

    Task<bool> HasReviewedSinceAsync(DateTimeOffset since);

    Task<bool> HasActivityInWeekAsync(DateOnly weekStart);
}

public enum ReminderAction
{
    None,
    SendReminder,
    SendRepeat,
    SendWeeklyReport,
}

public sealed record ReminderDecision(ReminderAction Action, ReminderState State, DateOnly? ReportWeek = null);

// Decides, on each tick, whether to send a reminder, its repeat or the weekly report (D63-D67). One action per tick.
public static class ReminderPlanner
{
    public static async Task<ReminderDecision> DecideAsync(
        ReminderPlan plan, ReminderState state, DateTimeOffset now, TimeZoneInfo zone, IReminderFacts facts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(facts);

        if (plan.Enabled)
        {
            ReminderDecision? reminder = await DecideReminderAsync(plan, state, now, zone, facts);
            if (reminder is not null)
            {
                return reminder;
            }

            ReminderDecision? repeat = await DecideRepeatAsync(plan, state, now, zone, facts);
            if (repeat is not null)
            {
                return repeat;
            }
        }

        return plan.WeeklyReport
            ? await DecideReportAsync(state, now, zone, facts) ?? None(state)
            : None(state);
    }

    // After the plan changed: a reminder time that only the new plan has in the past (a time added earlier today, or
    // reminders just turned on) is marked as dealt with, so it does not fire for a moment that has already passed.
    // A time both plans share keeps its state, so a held reminder (D65) survives an unrelated change.
    public static ReminderState SkipNewPast(ReminderPlan before, ReminderPlan after, ReminderState state, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(state);
        DateTimeOffset? latestAfter = after.Enabled ? ReminderSchedule.LatestAtOrBefore(after, now, zone) : null;
        DateTimeOffset? latestBefore = before.Enabled ? ReminderSchedule.LatestAtOrBefore(before, now, zone) : null;
        if (latestAfter is not DateTimeOffset added || added == latestBefore || added <= state.HandledSlot)
        {
            return state;
        }

        return state with { HandledSlot = added };
    }

    private static async Task<ReminderDecision?> DecideReminderAsync(
        ReminderPlan plan, ReminderState state, DateTimeOffset now, TimeZoneInfo zone, IReminderFacts facts)
    {
        DateTimeOffset? slot = ReminderSchedule.LatestAtOrBefore(plan, now, zone);
        if (slot is not DateTimeOffset due || (state.HandledSlot is DateTimeOffset handled && due <= handled))
        {
            return null;
        }

        bool wasHeld = state.HeldSlot == due;
        if (!wasHeld && now - due > ReminderPlan.MissedGrace)
        {
            return None(state with { HandledSlot = due });
        }

        if (await facts.DueCountAsync() == 0)
        {
            return None(state with { HandledSlot = due, HeldSlot = null });
        }

        if (facts.IsBusy())
        {
            return wasHeld ? None(state) : None(state with { HeldSlot = due });
        }

        return new ReminderDecision(
            ReminderAction.SendReminder,
            state with { HandledSlot = due, HeldSlot = null, SentAt = now, RepeatDecided = false });
    }

    private static async Task<ReminderDecision?> DecideRepeatAsync(
        ReminderPlan plan, ReminderState state, DateTimeOffset now, TimeZoneInfo zone, IReminderFacts facts)
    {
        if (state.SentAt is not DateTimeOffset sent || state.RepeatDecided || now - sent < ReminderPlan.RepeatAfter)
        {
            return null;
        }

        ReminderState decided = state with { RepeatDecided = true };
        bool superseded = ReminderSchedule.NextAfter(plan, sent, zone) is DateTimeOffset next && next <= now;
        if (superseded
            || !await facts.IsReminderStillShownAsync()
            || state.AnsweredAt >= sent
            || await facts.HasReviewedSinceAsync(sent)
            || await facts.DueCountAsync() == 0)
        {
            return None(decided);
        }

        return facts.IsBusy() ? null : new ReminderDecision(ReminderAction.SendRepeat, decided);
    }

    private static async Task<ReminderDecision?> DecideReportAsync(
        ReminderState state, DateTimeOffset now, TimeZoneInfo zone, IReminderFacts facts)
    {
        DateTimeOffset reportAt = ReminderSchedule.LatestReportAtOrBefore(now, zone);
        DateOnly week = LocalCalendar.WeekStart(LocalCalendar.LocalDate(reportAt, zone));
        if (state.ReportedWeek == week || facts.IsBusy())
        {
            return null;
        }

        ReminderState reported = state with { ReportedWeek = week };
        return await facts.HasActivityInWeekAsync(week)
            ? new ReminderDecision(ReminderAction.SendWeeklyReport, reported, week)
            : None(reported);
    }

    private static ReminderDecision None(ReminderState state) => new(ReminderAction.None, state);
}