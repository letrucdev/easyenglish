using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Notifications;
using EasyEnglish.App.Pages;

using H.NotifyIcon;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EasyEnglish.App;

// The notification-area icon and its menu (decision D25).
public sealed partial class TrayIconHost(SelectionCaptureService capture, ReminderHost reminders, DueCount dueCount, ILogger<TrayIconHost> logger) : IDisposable
{
    private static readonly TimeSpan HalfHour = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    private TaskbarIcon? icon;
    private MenuFlyoutSubItem? pauseMenu;
    private MenuFlyoutItem? resumeItem;
    private MenuFlyoutItem? reviewItem;
    private int dueItems;

    public void Create()
    {
        pauseMenu = new MenuFlyoutSubItem { Text = Texts.TrayPause, Icon = new FontIcon { Glyph = Glyphs.Pause } };
        pauseMenu.Items.Add(PauseItem(Texts.Interval(HalfHour), HalfHour));
        pauseMenu.Items.Add(PauseItem(Texts.Interval(OneHour), OneHour));
        pauseMenu.Items.Add(PauseItem(Texts.TrayPauseUntilResume, null));
        resumeItem = Item(Texts.TrayResume, Glyphs.Play, () => SetPaused(null, paused: false));
        resumeItem.Visibility = Visibility.Collapsed;

        MenuFlyout menu = new();
        menu.Opening += OnMenuOpening;
        menu.Items.Add(pauseMenu);
        menu.Items.Add(resumeItem);
        menu.Items.Add(new MenuFlyoutSeparator());
        reviewItem = Item(Texts.TrayReview, Glyphs.Review, () => App.ShowMainWindow(typeof(ReviewPage)));
        menu.Items.Add(reviewItem);
        menu.Items.Add(Item(Texts.TrayOpen, Glyphs.OpenWindow, () => App.ShowMainWindow(typeof(HomePage))));
        menu.Items.Add(Item(Texts.TraySettings, Glyphs.Settings, () => App.ShowMainWindow(typeof(SettingsPage))));
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(Item(Texts.TrayExit, Glyphs.Exit, App.ExitApp));

        icon = new TaskbarIcon
        {
            ToolTipText = Texts.TrayToolTip,
            IconSource = new BitmapImage(AppPaths.AppIconUri),
            ContextFlyout = menu,
            NoLeftClickDelay = true,
            LeftClickCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => App.ShowMainWindow(typeof(HomePage))),
        };
        icon.ForceCreate(enablesEfficiencyMode: false);
        reminders.Checked += OnRemindersChecked;
        dueCount.Changed += OnDueCountChanged;
    }

    // D25: the tray shows how many items are waiting, in the menu and the tooltip.
    private void OnDueCountChanged(object? sender, int count)
    {
        dueItems = count;
        if (reviewItem is not null)
        {
            reviewItem.Text = count > 0 ? Texts.TrayReviewDue(count) : Texts.TrayReview;
        }

        UpdateToolTip();
    }

    public void Dispose()
    {
        reminders.Checked -= OnRemindersChecked;
        dueCount.Changed -= OnDueCountChanged;
        icon?.Dispose();
    }

    private void OnRemindersChecked(object? sender, EventArgs e) => UpdateToolTip();

    // The phase 3 assessment: the tooltip also says when the next reminder comes.
    private void UpdateToolTip()
    {
        if (icon is null)
        {
            return;
        }

        string due = dueItems > 0 ? Texts.TrayToolTipDue(dueItems) : Texts.TrayToolTip;
        icon.ToolTipText = reminders.NextReminder() is DateTimeOffset next ? Texts.Sentences(due, Texts.TrayNextReminder(next)) : due;
    }

    private async void OnMenuOpening(object? sender, object e)
    {
        // A timed pause (D25) ends by itself, so the menu reads the state instead of remembering the last click.
        ShowPauseState(capture.IsPaused);
        try
        {
            await dueCount.RefreshAsync();
        }
#pragma warning disable CA1031 // Opening the tray menu must never end the tray app; the count is refreshed next time.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogRefreshFailed(logger, ex);
        }
    }

    private MenuFlyoutItem PauseItem(string text, TimeSpan? duration) => Item(text, null, () => SetPaused(duration, paused: true));

    private void SetPaused(TimeSpan? duration, bool paused)
    {
        if (paused)
        {
            capture.Pause(duration);
        }
        else
        {
            capture.Resume();
        }

        ShowPauseState(paused);
    }

    private void ShowPauseState(bool paused)
    {
        pauseMenu!.Visibility = paused ? Visibility.Collapsed : Visibility.Visible;
        resumeItem!.Visibility = paused ? Visibility.Visible : Visibility.Collapsed;
    }

    private static MenuFlyoutItem Item(string text, string? glyph, Action action)
    {
        MenuFlyoutItem item = new() { Text = text };
        if (glyph is not null)
        {
            item.Icon = new FontIcon { Glyph = glyph };
        }

        item.Click += (_, _) => action();
        return item;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not refresh the count of items due")]
    private static partial void LogRefreshFailed(ILogger logger, Exception exception);
}