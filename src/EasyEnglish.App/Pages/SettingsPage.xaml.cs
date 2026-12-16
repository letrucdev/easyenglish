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

public sealed partial class SettingsPage : ResponsivePage
{
    private const string ExeFilter = AppRules.ExeSuffix;
    private const string JsonFilter = ".json";

    public SettingsPage()
    {
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();

        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }

    public RemindersViewModel Reminders => ViewModel.Reminders;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Reminders.RefreshNotificationState();
        await ViewModel.LoadAsync();
    }

    private async void OnRemoveReminderTimeClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is ReminderTimeRow row
            && await Confirmation.AskAsync(XamlRoot, Texts.RemoveReminderTimeTitle(row.Value), Texts.RemoveReminderTimeQuestion, Texts.RemoveConfirm))
        {
            Reminders.RemoveTime(row);
        }
    }

    // Menu items inside item templates carry their provider row in Tag (flyouts do not inherit DataContext).
    private void OnMakeDefaultClick(object sender, RoutedEventArgs e) => WithRow(sender, ViewModel.MakeProviderDefaultCommand.Execute);

    private void OnMoveUpClick(object sender, RoutedEventArgs e) => WithRow(sender, ViewModel.MoveProviderUpCommand.Execute);

    private async void OnRemoveProviderClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is ProviderRowViewModel row
            && await Confirmation.AskAsync(XamlRoot, Texts.RemoveProviderTitle(row.ProviderName), Texts.RemoveProviderQuestion, Texts.RemoveConfirm))
        {
            ViewModel.RemoveProviderCommand.Execute(row);
        }
    }

    private static void WithRow(object sender, Action<ProviderRowViewModel> action)
    {
        if (((FrameworkElement)sender).Tag is ProviderRowViewModel row)
        {
            action(row);
        }
    }

    private async void OnRemovePrivateAppClick(object sender, RoutedEventArgs e) =>
        await RemoveAppAsync(sender, Texts.RemovePrivateAppQuestion, ViewModel.RemovePrivateAppCommand.Execute);

    private async void OnRemoveExcludedAppClick(object sender, RoutedEventArgs e) =>
        await RemoveAppAsync(sender, Texts.RemoveExcludedAppQuestion, ViewModel.RemoveExcludedAppCommand.Execute);

    private async void OnClearCacheClick(object sender, RoutedEventArgs e)
    {
        if (await Confirmation.AskAsync(XamlRoot, Texts.ClearCacheTitle, Texts.ClearCacheQuestion, Texts.ClearCacheConfirm))
        {
            await ViewModel.ClearCacheCommand.ExecuteAsync(null);
        }
    }

    private async Task RemoveAppAsync(object sender, string question, Action<AppRowViewModel> remove)
    {
        if (((FrameworkElement)sender).Tag is AppRowViewModel app
            && await Confirmation.AskAsync(XamlRoot, Texts.RemoveAppTitle(app.DisplayName), question, Texts.RemoveAppConfirm))
        {
            remove(app);
        }
    }

    private async void OnAddPrivateFromRunningClick(object sender, RoutedEventArgs e) => ViewModel.AddPrivateApps(await PickRunningAppsAsync());

    private async void OnAddExcludedFromRunningClick(object sender, RoutedEventArgs e) => ViewModel.AddExcludedApps(await PickRunningAppsAsync());

    private async void OnAddPrivateFromExeClick(object sender, RoutedEventArgs e) => ViewModel.AddPrivateApps(await PickExeFilesAsync());

    private async void OnAddExcludedFromExeClick(object sender, RoutedEventArgs e) => ViewModel.AddExcludedApps(await PickExeFilesAsync());

    private async Task<IReadOnlyList<AppIdentity>> PickRunningAppsAsync()
    {
        RunningAppsPanel panel = new();
        ContentDialog dialog = new()
        {
            XamlRoot = XamlRoot,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
            Title = Texts.RunningAppsTitle,
            Content = panel,
            PrimaryButtonText = Texts.AddSelectedAppsButton,
            CloseButtonText = Texts.CancelButtonText,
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
            CommitButtonText = Texts.PickExeCommit,
        };
        picker.FileTypeFilter.Add(ExeFilter);
        IReadOnlyList<PickFileResult> files = await picker.PickMultipleFilesAsync();
        return files.Select(file => AppIdentity.FromPath(file.Path)).ToList();
    }

    private async void OnExportClick(object sender, RoutedEventArgs e)
    {
        FileSavePicker picker = new(XamlRoot.ContentIslandEnvironment.AppWindowId)
        {
            SuggestedFileName = $"{Texts.ExportFileName}-{DateTime.Now:yyyy-MM-dd}",
            DefaultFileExtension = JsonFilter,
            SuggestedStartFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        picker.FileTypeChoices.Add(Texts.JsonFileType, [JsonFilter]);
        PickFileResult? file = await picker.PickSaveFileAsync();
        if (file is not null)
        {
            await ViewModel.ExportAsync(file.Path);
        }
    }

    private async void OnImportClick(object sender, RoutedEventArgs e)
    {
        FileOpenPicker picker = new(XamlRoot.ContentIslandEnvironment.AppWindowId)
        {
            SuggestedStartFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        picker.FileTypeFilter.Add(JsonFilter);
        PickFileResult? file = await picker.PickSingleFileAsync();
        if (file is not null && await ViewModel.ImportAsync(file.Path))
        {
            await App.RefreshDueCountAsync();
        }
    }
}