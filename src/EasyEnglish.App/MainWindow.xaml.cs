using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Pages;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.Graphics;

namespace EasyEnglish.App;

public sealed partial class MainWindow : Window
{
    // Navigation pane plus a settings-style content column (winui-design window sizing rubric).
    private const double WidthDip = 1100;
    private const double HeightDip = 760;

    // Small enough to sit beside another app; every page switches to its narrow layout below 640 px.
    private const double MinWidthDip = 420;
    private const double MinHeightDip = 480;

    private static readonly Dictionary<string, Type> Pages = new(StringComparer.Ordinal)
    {
        ["Home"] = typeof(HomePage),
        ["Review"] = typeof(ReviewPage),
        ["Notebook"] = typeof(NotebookPage),
        ["Settings"] = typeof(SettingsPage),
    };

    private object? pendingParameter;

    public MainWindow()
    {
        InitializeComponent();
        Title = Texts.AppDisplayName;
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(AppPaths.AppIconFile);

        double scale = WindowStyling.Scale(this);
        AppWindow.Resize(new SizeInt32((int)(WidthDip * scale), (int)(HeightDip * scale)));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = (int)(MinWidthDip * scale);
            presenter.PreferredMinimumHeight = (int)(MinHeightDip * scale);
        }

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
        AppTitleBar.IsPaneToggleButtonVisible = false;
        ContentFrame.Navigate(typeof(OnboardingPage));
    }

    public void Navigate(Type page, object? parameter = null)
    {
        Navigation.IsPaneVisible = true;
        AppTitleBar.IsPaneToggleButtonVisible = true;
        NavigationViewItem item = ItemFor(page);
        if (!ReferenceEquals(Navigation.SelectedItem, item))
        {
            pendingParameter = parameter;
            Navigation.SelectedItem = item;
        }
        else if (ContentFrame.CurrentSourcePageType != page || parameter is not null)
        {
            ContentFrame.Navigate(page, parameter);
        }
    }

    public void SetDueCount(int count)
    {
        DueBadge.Value = count;
        DueBadge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnPaneToggleRequested(TitleBar sender, object args) => Navigation.IsPaneOpen = !Navigation.IsPaneOpen;

    private NavigationViewItem ItemFor(Type page) =>
        page == typeof(SettingsPage) ? SettingsItem
        : page == typeof(ReviewPage) ? ReviewItem
        : page == typeof(NotebookPage) ? NotebookItem
        : HomeItem;

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        string tag = (args.SelectedItem as NavigationViewItem)?.Tag as string ?? "Home";
        Type page = Pages.GetValueOrDefault(tag, typeof(HomePage));
        object? parameter = pendingParameter;
        pendingParameter = null;
        if (ContentFrame.CurrentSourcePageType != page || parameter is not null)
        {
            ContentFrame.Navigate(page, parameter);
        }
    }
}