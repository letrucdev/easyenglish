using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Dictionary;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

using Windows.ApplicationModel;

namespace EasyEnglish.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    public const string StartupTaskId = "EasyEnglishStartup";

    private readonly SettingsStore settings;
    private readonly AnalysisService analysis;
    private readonly IChatClientFactory clients;
    private readonly IModelCatalog catalog;
    private readonly DpapiKeyStore keys;
    private readonly NotebookTransfer transfer;
    private bool loading;

    public SettingsViewModel(SettingsStore settings, AnalysisService analysis, IChatClientFactory clients, IModelCatalog catalog, DpapiKeyStore keys, DictionaryService dictionary, NotebookTransfer transfer, RemindersViewModel reminders)
    {
        this.settings = settings;
        this.analysis = analysis;
        this.clients = clients;
        this.catalog = catalog;
        this.keys = keys;
        this.transfer = transfer;
        Reminders = reminders;
        reminders.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RemindersViewModel.Enabled))
            {
                OnPropertyChanged(nameof(NeedsStartupWarning));
            }
        };
        DictionaryStatus = dictionary.IsAvailable ? Texts.DictionaryInstalled : Texts.DictionaryMissing;
        loading = true;
        AppSettings current = settings.Current;
        TriggerIndex = (int)current.Trigger;
        AutoPronounce = current.AutoPronounce;
        LevelIndex = (int)current.Level;
        Conversation = current.Goals.HasFlag(LearningGoals.Conversation);
        WorkReading = current.Goals.HasFlag(LearningGoals.WorkReading);
        Exams = current.Goals.HasFlag(LearningGoals.Exams);
        Basics = current.Goals.HasFlag(LearningGoals.Basics);
        AccentIndex = (int)current.DefaultAccent;
        ThemeIndex = (int)current.Theme;
        RetentionPercent = Math.Round(Math.Clamp(current.DesiredRetention, ReviewOptions.MinRetention, ReviewOptions.MaxRetention) * 100);
        NewItemsPerDay = Math.Clamp(current.NewItemsPerDay, 0, ReviewOptions.MaxNewItemsPerDay);
        MonthlyLimitUsd = current.MonthlyLimitMicroUsd is long limit ? limit / (double)Pricing.MicroUsdPerUsd : double.NaN;
        foreach (ProviderSetting provider in current.Providers)
        {
            ProviderRowViewModel row = new(provider, catalog, keys);
            row.IsExpanded = row.NeedsKey && !row.HasStoredKey;
            Track(row);
            Providers.Add(row);
        }

        PersistProviders();

        foreach (string app in current.PrivateApps)
        {
            PrivateApps.Add(new AppRowViewModel(AppIdentity.FromName(app, current.AppPaths.GetValueOrDefault(app))));
        }

        foreach (string app in current.ExcludedApps)
        {
            ExcludedApps.Add(new AppRowViewModel(AppIdentity.FromName(app, current.AppPaths.GetValueOrDefault(app))));
        }

        PrivateApps.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoPrivateApps));
        ExcludedApps.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoExcludedApps));

        loading = false;
    }

    public static IReadOnlyList<LevelOption> Levels => OnboardingViewModel.Levels;

    public static IReadOnlyList<string> Themes { get; } = [Texts.ThemeSystem, Texts.ThemeLight, Texts.ThemeDark];

    public ObservableCollection<ProviderRowViewModel> Providers { get; } = [];

    public ObservableCollection<AppRowViewModel> PrivateApps { get; } = [];

    public ObservableCollection<AppRowViewModel> ExcludedApps { get; } = [];

    public bool HasNoPrivateApps => PrivateApps.Count == 0;

    public bool HasNoExcludedApps => ExcludedApps.Count == 0;

    [ObservableProperty]
    public partial int TriggerIndex { get; set; }

    [ObservableProperty]
    public partial bool AutoPronounce { get; set; }

    [ObservableProperty]
    public partial int LevelIndex { get; set; }

    [ObservableProperty]
    public partial bool Conversation { get; set; }

    [ObservableProperty]
    public partial bool WorkReading { get; set; }

    [ObservableProperty]
    public partial bool Exams { get; set; }

    [ObservableProperty]
    public partial bool Basics { get; set; }

    [ObservableProperty]
    public partial int AccentIndex { get; set; }

    [ObservableProperty]
    public partial int ThemeIndex { get; set; }

    [ObservableProperty]
    public partial double MonthlyLimitUsd { get; set; }

    [ObservableProperty]
    public partial string SpendText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CacheStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLoadingSpend { get; set; }

    public string DictionaryStatus { get; }

    [ObservableProperty]
    public partial bool StartWithWindows { get; set; }

    public RemindersViewModel Reminders { get; }

    // Reminders are timed inside the running app (D68), so they need it to start with Windows.
    public bool NeedsStartupWarning => Reminders.Enabled && !StartWithWindows;

    [ObservableProperty]
    public partial bool StartupAvailable { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RetentionText))]
    public partial double RetentionPercent { get; set; }

    public string RetentionText => $"{RetentionPercent:0}%";

    public static double MinRetentionPercent => ReviewOptions.MinRetention * 100;

    public static double MaxRetentionPercent => ReviewOptions.MaxRetention * 100;

    public static double MaxNewItemsPerDay => ReviewOptions.MaxNewItemsPerDay;

    [ObservableProperty]
    public partial double NewItemsPerDay { get; set; }

    [ObservableProperty]
    public partial string TransferStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool TransferFailed { get; set; }

    [ObservableProperty]
    public partial bool IsTransferring { get; set; }

    public bool UsesGemini => Providers.Any(p => p.Provider == AiProvider.Gemini);

    public async Task ExportAsync(string path)
    {
        await RunTransferAsync(async () =>
        {
            await using FileStream file = new(path, FileMode.Create, FileAccess.Write, FileShare.None);
            return Texts.ExportDone(await transfer.ExportAsync(file));
        });
    }

    public async Task<bool> ImportAsync(string path)
    {
        return await RunTransferAsync(async () =>
        {
            await using FileStream file = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            ImportSummary summary = await transfer.ImportAsync(file);
            return Texts.ImportDone(summary.Added, summary.Merged);
        });
    }

    private async Task<bool> RunTransferAsync(Func<Task<string>> work)
    {
        IsTransferring = true;
        TransferStatus = string.Empty;
        TransferFailed = false;
        try
        {
            TransferStatus = await work();
            return true;
        }
        catch (InvalidDataException)
        {
            TransferFailed = true;
            TransferStatus = Texts.ImportFailed;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TransferFailed = true;
            TransferStatus = Texts.TransferFailed;
        }
        finally
        {
            IsTransferring = false;
        }

        return false;
    }

    public async Task LoadAsync()
    {
        IsLoadingSpend = true;
        MonthlySpend spent = await analysis.GetMonthlySpendAsync();
        IsLoadingSpend = false;
        SpendText = settings.Current.MonthlyLimitMicroUsd is long limit ? Texts.SpendWithLimit(spent, limit) : Texts.SpendValue(spent);
        ShowStartupState((await StartupTask.GetAsync(StartupTaskId)).State);
    }

    [RelayCommand]
    private void AddProvider()
    {
        ProviderRowViewModel row = ProviderRowViewModel.CreateDefault(catalog, keys);
        row.IsExpanded = true;
        Track(row);
        Providers.Add(row);
        PersistProviders();
    }

    [RelayCommand]
    private void RemoveProvider(ProviderRowViewModel row)
    {
        row.PropertyChanged -= OnProviderRowChanged;
        row.ForgetKeys();
        Providers.Remove(row);
        PersistProviders();
    }

    [RelayCommand]
    private void MoveProviderUp(ProviderRowViewModel row) => MoveProvider(row, Providers.IndexOf(row) - 1);

    [RelayCommand]
    private void MakeProviderDefault(ProviderRowViewModel row) => MoveProvider(row, 0);

    private void MoveProvider(ProviderRowViewModel row, int target)
    {
        int index = Providers.IndexOf(row);
        if (index > 0 && target >= 0 && target < index)
        {
            Providers.Move(index, target);
            PersistProviders();
        }
    }

    private void Track(ProviderRowViewModel row) => row.PropertyChanged += OnProviderRowChanged;

    // Provider, model and endpoint save as soon as they change, like Windows Settings; keys save with their own button.
    private void OnProviderRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ProviderRowViewModel.Provider) or nameof(ProviderRowViewModel.Model) or nameof(ProviderRowViewModel.Endpoint) or nameof(ProviderRowViewModel.HasStoredKey))
        {
            PersistProviders();
        }
    }

    private void PersistProviders()
    {
        for (int i = 0; i < Providers.Count; i++)
        {
            Providers[i].IsDefault = i == 0;
        }

        if (loading)
        {
            return;
        }

        List<ProviderSetting> saved = Providers.Where(p => !string.IsNullOrWhiteSpace(p.Model)).Select(p => p.ToSetting()).ToList();
        settings.Update(s => s.Providers = saved);
        clients.Reset();
        OnPropertyChanged(nameof(UsesGemini));
    }


    public void AddPrivateApps(IEnumerable<AppIdentity> apps) => AddApps(PrivateApps, apps, s => s.PrivateApps);

    public void AddExcludedApps(IEnumerable<AppIdentity> apps) => AddApps(ExcludedApps, apps, s => s.ExcludedApps);

    [RelayCommand]
    private void RemovePrivateApp(AppRowViewModel app) => RemoveApp(PrivateApps, app, s => s.PrivateApps);

    [RelayCommand]
    private void RemoveExcludedApp(AppRowViewModel app) => RemoveApp(ExcludedApps, app, s => s.ExcludedApps);

    [RelayCommand]
    private async Task ClearCacheAsync()
    {
        CacheStatus = string.Empty;
        await analysis.ClearCacheAsync();
        CacheStatus = Texts.CacheClearedStatus;
    }

    partial void OnTriggerIndexChanged(int value) => Save(s => s.Trigger = (TriggerMode)value);

    partial void OnAutoPronounceChanged(bool value) => Save(s => s.AutoPronounce = value);

    partial void OnLevelIndexChanged(int value) => Save(s => s.Level = (CefrLevel)value);

    partial void OnConversationChanged(bool value) => SaveGoals();

    partial void OnWorkReadingChanged(bool value) => SaveGoals();

    partial void OnExamsChanged(bool value) => SaveGoals();

    partial void OnBasicsChanged(bool value) => SaveGoals();

    partial void OnAccentIndexChanged(int value) => Save(s => s.DefaultAccent = (Accent)value);

    partial void OnThemeIndexChanged(int value) => Save(s => s.Theme = (AppTheme)value);

    partial void OnRetentionPercentChanged(double value) =>
        Save(s => s.DesiredRetention = Math.Clamp(Math.Round(value) / 100, ReviewOptions.MinRetention, ReviewOptions.MaxRetention));

    partial void OnNewItemsPerDayChanged(double value)
    {
        if (!double.IsNaN(value))
        {
            Save(s => s.NewItemsPerDay = (int)Math.Clamp(Math.Round(value), 0, ReviewOptions.MaxNewItemsPerDay));
        }
    }

    partial void OnMonthlyLimitUsdChanged(double value) =>
        Save(s => s.MonthlyLimitMicroUsd = double.IsNaN(value) || value < 0 ? null : (long)Math.Round(value * Pricing.MicroUsdPerUsd));

    partial void OnStartWithWindowsChanged(bool value)
    {
        OnPropertyChanged(nameof(NeedsStartupWarning));
        ApplyStartupChange(value);
    }

    private void ApplyStartupChange(bool value)
    {
        if (!loading)
        {
            _ = ApplyStartupAsync(value);
        }
    }

    // Windows or a policy may refuse: the switch then shows what Windows decided, not what was asked.
    private async Task ApplyStartupAsync(bool enable)
    {
        StartupTask task = await StartupTask.GetAsync(StartupTaskId);
        if (enable)
        {
            ShowStartupState(await task.RequestEnableAsync());
        }
        else
        {
            task.Disable();
            ShowStartupState(task.State);
        }
    }

    private void ShowStartupState(StartupTaskState state)
    {
        loading = true;
        StartWithWindows = state is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        StartupAvailable = state is not (StartupTaskState.DisabledByUser or StartupTaskState.DisabledByPolicy or StartupTaskState.EnabledByPolicy);
        loading = false;
    }

    private void SaveGoals()
    {
        LearningGoals goals = LearningGoals.None;
        goals |= Conversation ? LearningGoals.Conversation : LearningGoals.None;
        goals |= WorkReading ? LearningGoals.WorkReading : LearningGoals.None;
        goals |= Exams ? LearningGoals.Exams : LearningGoals.None;
        goals |= Basics ? LearningGoals.Basics : LearningGoals.None;
        Save(s => s.Goals = goals);
    }

    private void Save(Action<AppSettings> change)
    {
        if (!loading)
        {
            settings.Update(change);
        }
    }

    private void AddApps(ObservableCollection<AppRowViewModel> list, IEnumerable<AppIdentity> apps, Func<AppSettings, List<string>> target)
    {
        foreach (AppIdentity app in apps)
        {
            string name = AppRules.Normalize(app.ProcessName);
            if (name.Length == 0 || list.Any(row => string.Equals(row.ProcessName, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            list.Add(new AppRowViewModel(app with { ProcessName = name }));
            settings.Update(s =>
            {
                target(s).Add(name);
                if (app.ExePath is not null)
                {
                    s.AppPaths[name] = app.ExePath;
                }
            });
        }
    }

    private void RemoveApp(ObservableCollection<AppRowViewModel> list, AppRowViewModel app, Func<AppSettings, List<string>> target)
    {
        list.Remove(app);
        settings.Update(s => target(s).RemoveAll(a => string.Equals(a, app.ProcessName, StringComparison.OrdinalIgnoreCase)));
    }
}