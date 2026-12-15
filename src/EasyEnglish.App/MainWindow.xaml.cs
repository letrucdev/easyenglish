using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Pages;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.Graphics;

namespace EasyEnglish.App;

public sealed partial class MainWindow : Window
{
    // Navigation pane plus a settings-style content column (winui-design window sizing rubric).
    private const double WidthDip = 1100;
    private const double HeightDip = 760;

    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon("Assets/AppIcon.ico");

        double scale = WindowStyling.Scale(this);
        AppWindow.Resize(new SizeInt32((int)(WidthDip * scale), (int)(HeightDip * scale)));

        // Closing only hides the window; EasyEnglish keeps running in the notification area.
        AppWindow.Closing += (sender, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };
    }

    public void ShowOnboarding()
    {
        Navigation.IsPaneVisible = false;
        ContentFrame.Navigate(typeof(OnboardingPage));
    }

    public void Navigate(Type page)
    {
        Navigation.IsPaneVisible = true;
        NavigationViewItem item = page == typeof(SettingsPage) ? SettingsItem : HomeItem;
        if (!ReferenceEquals(Navigation.SelectedItem, item))
        {
            Navigation.SelectedItem = item;
        }
        else if (ContentFrame.CurrentSourcePageType != page)
        {
            ContentFrame.Navigate(page);
        }
    }

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        Type page = (args.SelectedItem as NavigationViewItem)?.Tag as string == "Settings" ? typeof(SettingsPage) : typeof(HomePage);
        if (ContentFrame.CurrentSourcePageType != page)
        {
            ContentFrame.Navigate(page);
        }
    }
}