using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace EasyEnglish.App.Pages;

public sealed partial class HomePage : Page
{
    public HomePage()
    {
        ViewModel = App.Services.GetRequiredService<HomeViewModel>();
        InitializeComponent();
        Responsive.Track(this, LayoutRoot);
    }

    public HomeViewModel ViewModel { get; }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await ViewModel.RefreshAsync();
        await App.RefreshDueCountAsync();
    }

    private void OnOpenSettingsClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(SettingsPage));

    private void OnStartReviewClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(ReviewPage));

    private void OnOpenNotebookClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(NotebookPage));
}