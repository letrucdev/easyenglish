using EasyEnglish.App.Settings;
using EasyEnglish.Core.Reminders;
using EasyEnglish.Core.Review;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.System.Power;

namespace EasyEnglish.App.Notifications;

// Runs the reminder plan inside the tray app (D68): a check every minute and after the computer wakes, so the time
// of day is read from the clock each time rather than from elapsed timer time. Everything runs on the UI thread.
public sealed partial class ReminderHost(
    SettingsStore settings,
    ReminderStateStore stateStore,
    ReviewService review,
    WeeklyReportService reports,
    ReviewNotifications notifications,
    TimeProvider clock,
    ILogger<ReminderHost> logger) : IReminderFacts, IDisposable
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);

    private DispatcherQueueTimer? timer;
    private ReminderPlan plan = settings.Current.ToReminderPlan();

    // A changed plan waits here until no check is running, so a check never saves state computed from the old one.
    private ReminderPlan? pendingPlan;
    private bool checking;

    public void Start(DispatcherQueue dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        timer = dispatcher.CreateTimer();
        timer.Interval = TickInterval;
        timer.IsRepeating = true;
        timer.Tick += async (_, _) => await CheckAsync();
        timer.Start();
        settings.Changed += (_, _) => dispatcher.TryEnqueue(OnSettingsChanged);
        PowerManager.SystemSuspendStatusChanged += (_, _) => dispatcher.TryEnqueue(async () =>
        {
            // The learner may have travelled; .NET caches the local time zone.
            TimeZoneInfo.ClearCachedData();
            await CheckAsync();
        });
        dispatcher.TryEnqueue(async () => await CheckAsync());
    }

    // When the next reminder will come, for the Reminders card (null when reminders are off or no time is set).
    public DateTimeOffset? NextReminder()
    {
        ReminderPlan current = settings.Current.ToReminderPlan();
        return current.Enabled ? ReminderSchedule.NextAfter(current, clock.GetUtcNow(), clock.LocalTimeZone) : null;
    }

    public void Dispose() => timer?.Stop();

    public async Task<int> DueCountAsync() => (await review.GetCountsAsync()).Due;

    public bool IsBusy() => BusyState.IsBusy();

    public Task<bool> IsReminderStillShownAsync() => ReviewNotifications.IsReminderStillShownAsync();

    public Task<bool> HasReviewedSinceAsync(DateTimeOffset since) => review.HasReviewedSinceAsync(since);

    public async Task<bool> HasActivityInWeekAsync(DateOnly weekStart) => (await reports.GetAsync(weekStart)).HasActivity;

    private async Task CheckAsync()
    {
        if (checking)
        {
            return;
        }

        checking = true;
        try
        {
            ApplyPendingPlan();
            if (!ReviewNotifications.IsEnabled)
            {
                return;
            }

            ReminderDecision decision = await ReminderPlanner.DecideAsync(plan, stateStore.Current, clock.GetUtcNow(), clock.LocalTimeZone, this);
            if (decision.State != stateStore.Current)
            {
                stateStore.Save(decision.State);
            }

            switch (decision.Action)
            {
                case ReminderAction.SendReminder:
                    await notifications.ShowReminderAsync(repeat: false);
                    break;
                case ReminderAction.SendRepeat:
                    await notifications.ShowReminderAsync(repeat: true);
                    break;
                case ReminderAction.SendWeeklyReport when decision.ReportWeek is DateOnly week:
                    await notifications.ShowWeeklyReportAsync(week);
                    break;
            }
        }
#pragma warning disable CA1031 // A timer callback must never end the tray app; the failure is logged and the next tick retries.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogCheckFailed(logger, ex);
        }
        finally
        {
            checking = false;
        }
    }

    private async void OnSettingsChanged()
    {
        ReminderPlan changed = settings.Current.ToReminderPlan();
        if (SamePlan(changed, pendingPlan ?? plan))
        {
            return;
        }

        pendingPlan = changed;
        await CheckAsync();
    }

    // A time added or reminders turned on later must not fire for a moment that has already passed.
    private void ApplyPendingPlan()
    {
        if (pendingPlan is not ReminderPlan changed)
        {
            return;
        }

        ReminderState state = ReminderPlanner.SkipNewPast(plan, changed, stateStore.Current, clock.GetUtcNow(), clock.LocalTimeZone);
        plan = changed;
        pendingPlan = null;
        if (state != stateStore.Current)
        {
            stateStore.Save(state);
        }
    }

    private static bool SamePlan(ReminderPlan a, ReminderPlan b) =>
        a.Enabled == b.Enabled
        && a.WeeklyReport == b.WeeklyReport
        && a.Times.SequenceEqual(b.Times)
        && a.Days.Order().SequenceEqual(b.Days.Order());

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reminder check failed")]
    private static partial void LogCheckFailed(ILogger logger, Exception exception);
}