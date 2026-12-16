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

    // Menu items inside item templates carry their provider row in Tag (flyouts do not inherit DataContext).
    private void OnMakeDefaultClick(object sender, RoutedEventArgs e) => WithRow(sender, ViewModel.MakeProviderDefaultCommand.Execute);

    private void OnMoveUpClick(object sender, RoutedEventArgs e) => WithRow(sender, ViewModel.MoveProviderUpCommand.Execute);

    private void OnRemoveProviderClick(object sender, RoutedEventArgs e) => WithRow(sender, ViewModel.RemoveProviderCommand.Execute);

    private static void WithRow(object sender, Action<ProviderRowViewModel> action)
    {
        if (((FrameworkElement)sender).Tag is ProviderRowViewModel row)
        {
            action(row);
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