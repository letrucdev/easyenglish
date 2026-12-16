using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Pages;

using H.NotifyIcon;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EasyEnglish.App;

// The notification-area icon and its menu (decision D25).
public sealed class TrayIconHost(SelectionCaptureService capture) : IDisposable
{
    private static readonly TimeSpan HalfHour = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    private TaskbarIcon? icon;
    private MenuFlyoutSubItem? pauseMenu;
    private MenuFlyoutItem? resumeItem;
    private MenuFlyoutItem? reviewItem;

    public void Create()
    {
        pauseMenu = new MenuFlyoutSubItem { Text = Texts.Get("TrayPause"), Icon = new FontIcon { Glyph = "" } };
        pauseMenu.Items.Add(PauseItem(Texts.Get("TrayPause30"), HalfHour));
        pauseMenu.Items.Add(PauseItem(Texts.Get("TrayPause60"), OneHour));
        pauseMenu.Items.Add(PauseItem(Texts.Get("TrayPauseUntilResume"), null));
        resumeItem = Item(Texts.Get("TrayResume"), "", () => SetPaused(null, paused: false));
        resumeItem.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;

        MenuFlyout menu = new();
        menu.Opening += async (_, _) => await App.RefreshDueCountAsync();
        menu.Items.Add(pauseMenu);
        menu.Items.Add(resumeItem);
        menu.Items.Add(new MenuFlyoutSeparator());
        reviewItem = Item(Texts.Get("TrayReview"), "", () => App.ShowMainWindow(typeof(ReviewPage)));
        menu.Items.Add(reviewItem);
        menu.Items.Add(Item(Texts.Get("TrayOpen"), "", () => App.ShowMainWindow(typeof(HomePage))));
        menu.Items.Add(Item(Texts.Get("TraySettings"), "", () => App.ShowMainWindow(typeof(SettingsPage))));
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(Item(Texts.Get("TrayExit"), "", App.ExitApp));

        icon = new TaskbarIcon
        {
            ToolTipText = Texts.Get("TrayToolTip"),
            IconSource = new BitmapImage(new Uri("ms-appx:///Assets/AppIcon.ico")),
            ContextFlyout = menu,
            NoLeftClickDelay = true,
            LeftClickCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => App.ShowMainWindow(typeof(HomePage))),
        };
        icon.ForceCreate(enablesEfficiencyMode: false);
    }

    // D25: the tray shows how many items are waiting, in the menu and the tooltip.
    public void SetDueCount(int count)
    {
        if (reviewItem is not null)
        {
            reviewItem.Text = count > 0 ? Texts.TrayReviewDue(count) : Texts.Get("TrayReview");
        }

        if (icon is not null)
        {
            icon.ToolTipText = count > 0 ? Texts.TrayToolTipDue(count) : Texts.Get("TrayToolTip");
        }
    }

    public void Dispose() => icon?.Dispose();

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

        pauseMenu!.Visibility = paused ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
        resumeItem!.Visibility = paused ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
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
}