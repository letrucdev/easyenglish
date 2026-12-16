using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

namespace EasyEnglish.App.ViewModels;

public sealed partial class HomeViewModel(
    NotebookService notebook,
    ReviewService review,
    AnalysisService analysis,
    SettingsStore settings,
    SelectionCaptureService capture) : ObservableObject
{
    [ObservableProperty]
    public partial string SavedCount { get; set; } = "0";

    [ObservableProperty]
    public partial string LeechText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DueTotal { get; set; } = "0";

    [ObservableProperty]
    public partial string DueDetail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool CanReview { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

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
        NoProvider = settings.Current.Providers.Count == 0;
        HotkeyFailed = !capture.HotkeyAvailable;
        IsPaused = capture.IsPaused;
        IsLoading = true;
        try
        {
            int saved = await notebook.CountAsync();
            int leeches = (await notebook.ListAsync(new NotebookQuery(OnlyLeeches: true))).Count;
            ReviewCounts counts = await review.GetCountsAsync();
            SavedCount = saved.ToString(CultureInfo.CurrentCulture);
            LeechText = leeches > 0 ? Texts.LeechCount(leeches) : string.Empty;
            DueTotal = counts.Total.ToString(CultureInfo.CurrentCulture);
            CanReview = counts.Total > 0;
            DueDetail = counts.Total > 0 ? Texts.DueBreakdown(counts.Due, counts.New)
                : saved == 0 ? Texts.Get("DueEmptyNotebook")
                : await review.GetNextDueAsync() is DateTimeOffset next ? Texts.NextReviewAt(next)
                : Texts.Get("DueNothing");
            MonthSpend = Texts.SpendValue(await analysis.GetMonthlySpendMicroUsdAsync());
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void Resume()
    {
        capture.Resume();
        IsPaused = false;
    }
}