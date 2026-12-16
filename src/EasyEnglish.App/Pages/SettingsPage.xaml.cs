using EasyEnglish.App.Controls;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.Storage.Pickers;

namespace EasyEnglish.App.Pages;

public sealed partial class SettingsPage : Page
{
    private const string ExeFilter = ".exe";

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

    private void OnRemovePrivateAppClick(object sender, RoutedEventArgs e) => WithApp(sender, ViewModel.RemovePrivateAppCommand.Execute);

    private void OnRemoveExcludedAppClick(object sender, RoutedEventArgs e) => WithApp(sender, ViewModel.RemoveExcludedAppCommand.Execute);

    private async void OnAddPrivateFromRunningClick(object sender, RoutedEventArgs e) => ViewModel.AddPrivateApps(await PickRunningAppsAsync());

    private async void OnAddExcludedFromRunningClick(object sender, RoutedEventArgs e) => ViewModel.AddExcludedApps(await PickRunningAppsAsync());

    private async void OnAddPrivateFromExeClick(object sender, RoutedEventArgs e) => ViewModel.AddPrivateApps(await PickExeFilesAsync());

    private async void OnAddExcludedFromExeClick(object sender, RoutedEventArgs e) => ViewModel.AddExcludedApps(await PickExeFilesAsync());

    private static void WithApp(object sender, Action<AppRowViewModel> action)
    {
        if (((FrameworkElement)sender).Tag is AppRowViewModel app)
        {
            action(app);
        }
    }

    private async Task<IReadOnlyList<AppIdentity>> PickRunningAppsAsync()
    {
        RunningAppsPanel panel = new();
        ContentDialog dialog = new()
        {
            XamlRoot = XamlRoot,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
            Title = Texts.Get("RunningAppsTitle"),
            Content = panel,
            PrimaryButtonText = Texts.Get("AddSelectedAppsButton"),
            CloseButtonText = Texts.Get("CancelButtonText"),
            DefaultButton = ContentDialogButton.Primary,
            IsPrimaryButtonEnabled = false,
        };
        panel.SelectionCountChanged += (_, count) => dialog.IsPrimaryButtonEnabled = count > 0;
        return await dialog.ShowAsync() == ContentDialogResult.Primary ? panel.SelectedApps : [];
    }

    private async Task<IReadOnlyList<AppIdentity>> PickExeFilesAsync()
    {
        FileOpenPicker picker = new(XamlRoot.ContentIslandEnvironment.AppWindowId)
        {
            SuggestedStartFolder = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            CommitButtonText = Texts.Get("PickExeCommit"),
        };
        picker.FileTypeFilter.Add(ExeFilter);
        IReadOnlyList<PickFileResult> files = await picker.PickMultipleFilesAsync();
        return files.Select(file => AppIdentity.FromPath(file.Path)).ToList();
    }
}