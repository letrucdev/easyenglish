using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.App.ViewModels;

public sealed partial class HomeViewModel(
    NotebookService notebook,
    AnalysisService analysis,
    SettingsStore settings,
    SelectionCaptureService capture) : ObservableObject
{
    [ObservableProperty]
    public partial string SavedCount { get; set; } = "0";

    [ObservableProperty]
    public partial string MonthSpend { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NoProvider { get; set; }

    [ObservableProperty]
    public partial bool HotkeyFailed { get; set; }

    [ObservableProperty]
    public partial bool IsPaused { get; set; }

    public async Task RefreshAsync()
    {
        SavedCount = (await notebook.CountAsync()).ToString(System.Globalization.CultureInfo.CurrentCulture);
        MonthSpend = Texts.SpendValue(await analysis.GetMonthlySpendMicroUsdAsync());
        NoProvider = settings.Current.Providers.Count == 0;
        HotkeyFailed = !capture.HotkeyAvailable;
        IsPaused = capture.IsPaused;
    }

    [RelayCommand]
    private void Resume()
    {
        capture.Resume();
        IsPaused = false;
    }
}