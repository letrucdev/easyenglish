using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace EasyEnglish.App.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await ViewModel.LoadAsync();
    }

    // Buttons inside item templates get their row from the container's DataContext.
    private void OnMoveUpClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is ProviderRowViewModel row)
        {
            ViewModel.MoveProviderUpCommand.Execute(row);
        }
    }

    private void OnRemoveProviderClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is ProviderRowViewModel row)
        {
            ViewModel.RemoveProviderCommand.Execute(row);
        }
    }

    private void OnRemovePrivateAppClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is string app)
        {
            ViewModel.RemovePrivateAppCommand.Execute(app);
        }
    }

    private void OnRemoveExcludedAppClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is string app)
        {
            ViewModel.RemoveExcludedAppCommand.Execute(app);
        }
    }
}