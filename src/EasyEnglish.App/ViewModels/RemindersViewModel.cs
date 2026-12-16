using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Notifications;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Reminders;

using Windows.System;

namespace EasyEnglish.App.ViewModels;

// Settings > Reminders (D62, D63, D67). Every change is saved at once; the reminder host picks it up.
public sealed partial class RemindersViewModel : ObservableObject
{
    private static readonly TimeOnly FirstAddedTime = new(18, 0);
    private static readonly Uri NotificationSettings = new("ms-settings:notifications");

    // Monday first, as Vietnamese calendars show the week.
    private static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    private readonly SettingsStore settings;
    private readonly ReminderHost host;
    private readonly ReviewNotifications notifications;
    private readonly bool loading;

    public RemindersViewModel(SettingsStore settings, ReminderHost host, ReviewNotifications notifications)
    {
        this.settings = settings;
        this.host = host;
        this.notifications = notifications;
        loading = true;
        ReminderPlan plan = settings.Current.ToReminderPlan();
        Enabled = plan.Enabled;
        WeeklyReport = plan.WeeklyReport;
        foreach (TimeOnly time in plan.Times)
        {
            Times.Add(Track(new ReminderTimeRow(time)));
        }

        Days = WeekOrder.Select(d => Track(new WeekdayToggle(d, Texts.Get($"Weekday{d}"), plan.Days.Contains(d)))).ToList();
        Times.CollectionChanged += (_, _) => OnTimesChanged();
        loading = false;
        NextReminderText = Texts.NextReminder(host.NextReminder());
    }

    public ObservableCollection<ReminderTimeRow> Times { get; } = [];

    public IReadOnlyList<WeekdayToggle> Days { get; }

    public bool CanAddTime => Times.Count < ReminderPlan.MaxTimes;

    public bool HasNoTimes => Times.Count == 0;

    [ObservableProperty]
    public partial bool Enabled { get; set; }

    [ObservableProperty]
    public partial bool WeeklyReport { get; set; }

    [ObservableProperty]
    public partial string NextReminderText { get; set; }

    [ObservableProperty]
    public partial bool NotificationsBlocked { get; set; }

    [ObservableProperty]
    public partial bool IsSendingTest { get; set; }

    public void Load() => NotificationsBlocked = !ReviewNotifications.IsEnabled;

    // A new time one hour after the latest one, so two rows never start equal.
    [RelayCommand(CanExecute = nameof(CanAddTime))]
    private void AddTime()
    {
        TimeOnly time = Times.Count == 0 ? FirstAddedTime : Times.Max(t => t.Value).AddHours(1);
        while (Times.Any(t => t.Value == time))
        {
            time = time.AddHours(1);
        }

        Times.Add(Track(new ReminderTimeRow(time)));
    }

    // The page asks first (D50).
    public void RemoveTime(ReminderTimeRow row) => Times.Remove(row);

    [RelayCommand]
    private async Task SendTestAsync()
    {
        IsSendingTest = true;
        try
        {
            await notifications.ShowTestAsync();
        }
        finally
        {
            IsSendingTest = false;
        }
    }

    [RelayCommand]
    private static async Task OpenNotificationSettingsAsync() => await Launcher.LaunchUriAsync(NotificationSettings);

    partial void OnEnabledChanged(bool value) => Save();

    partial void OnWeeklyReportChanged(bool value) => Save();

    private void OnTimesChanged()
    {
        OnPropertyChanged(nameof(CanAddTime));
        OnPropertyChanged(nameof(HasNoTimes));
        AddTimeCommand.NotifyCanExecuteChanged();
        Save();
    }

    private T Track<T>(T row)
        where T : ObservableObject
    {
        row.PropertyChanged += (_, _) => OnRowChanged(row);
        return row;
    }

    // A time set equal to another one merges into it, as the saved settings keep each time once.
    private void OnRowChanged(ObservableObject row)
    {
        if (row is ReminderTimeRow time && Times.Count(t => t.Value == time.Value) > 1)
        {
            Times.Remove(time);
            return;
        }

        Save();
    }

    private void Save()
    {
        if (loading)
        {
            return;
        }

        settings.Update(s =>
        {
            s.RemindersEnabled = Enabled;
            s.WeeklyReport = WeeklyReport;
            s.ReminderTimes = Times.Select(t => t.Value).Distinct().Order().ToList();
            s.ReminderDays = Days.Where(d => d.IsOn).Select(d => d.Day).ToList();
        });
        NextReminderText = Texts.NextReminder(host.NextReminder());
    }
}

// One reminder time; TimePicker binds to a TimeSpan.
public sealed partial class ReminderTimeRow(TimeOnly time) : ObservableObject
{
    [ObservableProperty]
    public partial TimeSpan Time { get; set; } = time.ToTimeSpan();

    public TimeOnly Value => TimeOnly.FromTimeSpan(Time);
}

public sealed partial class WeekdayToggle(DayOfWeek day, string label, bool isOn) : ObservableObject
{
    public DayOfWeek Day { get; } = day;

    public string Label { get; } = label;

    [ObservableProperty]
    public partial bool IsOn { get; set; } = isOn;
}