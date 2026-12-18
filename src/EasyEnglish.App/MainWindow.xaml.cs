using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Pages;

using Microsoft.Extensions.DependencyInjection;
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

    private readonly Dictionary<NavigationViewItem, Type> pages;
    private object? pendingParameter;

    public MainWindow()
    {
        InitializeComponent();
        pages = new() { [HomeItem] = typeof(HomePage), [ReviewItem] = typeof(ReviewPage), [NotebookItem] = typeof(NotebookPage), [SettingsItem] = typeof(SettingsPage) };
        Title = Texts.AppDisplayName;
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(AppPaths.AppIconPath);
        App.Services.GetRequiredService<ThemeService>().Track(this);

        DueCount dueCount = App.Services.GetRequiredService<DueCount>();
        SetDueCount(dueCount.Current);
        dueCount.Changed += (_, count) => SetDueCount(count);

        double scale = WindowStyling.Scale(this);
        AppWindow.Resize(new SizeInt32((int)(WidthDip * scale), (int)(HeightDip * scale)));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = (int)(MinWidthDip * scale);
            presenter.PreferredMinimumHeight = (int)(MinHeightDip * scale);
        }

        // Closing only hides the window; EasyEnglish keeps running in the notification area. Before the terms are
        // agreed to nothing runs in the background, so closing exits (D113).
        AppWindow.Closing += (sender, args) =>
        {
            if (App.IsExiting)
            {
                return;
            }

            args.Cancel = true;
            if (App.TermsAccepted)
            {
                AppWindow.Hide();
            }
            else
            {
                App.ExitApp();
            }
        };
    }

    // Asked over an empty window: pages read the state of capture and the hotkey, which start only after the user agrees.
    public async Task<bool> AskTermsAsync()
    {
        HidePane();
        FrameworkElement root = (FrameworkElement)Content;
        if (!root.IsLoaded)
        {
            TaskCompletionSource loaded = new();
            root.Loaded += (_, _) => loaded.TrySetResult();
            await loaded.Task;
        }

        return await TermsPrompt.AskAsync(root.XamlRoot);
    }

    public void ShowOnboarding()
    {
        HidePane();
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

    private void HidePane()
    {
        Navigation.IsPaneVisible = false;
        AppTitleBar.IsPaneToggleButtonVisible = false;
    }

    private void SetDueCount(int count)
    {
        DueBadge.Value = count;
        DueBadge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnPaneToggleRequested(TitleBar sender, object args) => Navigation.IsPaneOpen = !Navigation.IsPaneOpen;

    private NavigationViewItem ItemFor(Type page) => pages.FirstOrDefault(p => p.Value == page).Key ?? HomeItem;

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        Type page = args.SelectedItem is NavigationViewItem item ? pages.GetValueOrDefault(item, typeof(HomePage)) : typeof(HomePage);
        object? parameter = pendingParameter;
        pendingParameter = null;
        if (ContentFrame.CurrentSourcePageType != page || parameter is not null)
        {
            ContentFrame.Navigate(page, parameter);
        }
    }
}