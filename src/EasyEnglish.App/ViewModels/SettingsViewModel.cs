using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Capture;
using EasyEnglish.Core.Dictionary;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

using Windows.ApplicationModel;
using Windows.System;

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
    // The retention slider works in whole per cent; the settings keep a share (0.9 = 90 %).
    private const double PercentPerShare = 100;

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
        TriggerIndex = Choices.IndexOf(Triggers, current.Trigger);
        AutoPronounce = current.AutoPronounce;
        LevelIndex = Choices.IndexOf(Levels, current.Level);
        Conversation = current.Goals.HasFlag(LearningGoals.Conversation);
        WorkReading = current.Goals.HasFlag(LearningGoals.WorkReading);
        Exams = current.Goals.HasFlag(LearningGoals.Exams);
        Basics = current.Goals.HasFlag(LearningGoals.Basics);
        AccentIndex = Choices.IndexOf(Accents, current.DefaultAccent);
        ThemeIndex = Choices.IndexOf(Themes, current.Theme);
        ReviewOptions review = new(current.DesiredRetention, current.NewItemsPerDay);
        RetentionPercent = Math.Round(review.DesiredRetention * PercentPerShare);
        NewItemsPerDay = review.NewItemsPerDay;
        ListeningQuestions = current.ListeningQuestions;
        SpeakingQuestions = current.SpeakingQuestions;
        MonthlyLimitUsd = current.MonthlyLimitMicroUsd is long limit ? (double)Pricing.ToUsd(limit) : double.NaN;
        foreach (ProviderSetting provider in current.Providers)
        {
            ProviderRowViewModel row = new(provider, catalog, keys, settings);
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

    // The number boxes for money stop where Pricing stops.
    public static double MaxUsd => (double)Pricing.MaxUsd;

    public static IReadOnlyList<ChoiceItem> Levels => OnboardingViewModel.Levels;

    public static IReadOnlyList<ChoiceItem> Triggers { get; } =
        [new Choice<TriggerMode>(TriggerMode.ButtonFirst, Texts.TriggerButton), new Choice<TriggerMode>(TriggerMode.AutoPopup, Texts.TriggerAuto), new Choice<TriggerMode>(TriggerMode.HotkeyOnly, Texts.TriggerHotkey)];

    public static IReadOnlyList<ChoiceItem> Accents { get; } = [new Choice<Accent>(Accent.American, Texts.AccentUs), new Choice<Accent>(Accent.British, Texts.AccentUk)];

    public static IReadOnlyList<ChoiceItem> Themes { get; } =
        [new Choice<AppTheme>(AppTheme.System, Texts.ThemeSystem), new Choice<AppTheme>(AppTheme.Light, Texts.ThemeLight), new Choice<AppTheme>(AppTheme.Dark, Texts.ThemeDark)];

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
    public partial string LimitWarning { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CacheStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLoadingSpend { get; set; }

    public string DictionaryStatus { get; }

    public string AppVersion { get; } = Texts.AppVersion(Package.Current.Id.Version);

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

    public string RetentionText => Texts.Percent(RetentionPercent / PercentPerShare);

    public static double MinRetentionPercent => ReviewOptions.MinRetention * PercentPerShare;

    public static double MaxRetentionPercent => ReviewOptions.MaxRetention * PercentPerShare;

    public static double MaxNewItemsPerDay => ReviewOptions.MaxNewItemsPerDay;

    [ObservableProperty]
    public partial double NewItemsPerDay { get; set; }

    [ObservableProperty]
    public partial bool ListeningQuestions { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSpeechRecognitionMissing))]
    public partial bool SpeakingQuestions { get; set; }

    // D115: the cards say when Windows lacks what a question needs, so a switched-on type that never appears is explained.
    public string ListeningDescription => SpeechService.HasVoice(settings.Current.DefaultAccent) ? Texts.ListeningQuestionsDescription : Texts.ListeningNoVoice;

    public bool ShowSpeechRecognitionMissing => SpeakingQuestions && !PronunciationListener.IsInstalled;

    // English (United States) and its speech recognition feature are added under Time & language > Language & region.
    [RelayCommand]
    private static async Task OpenLanguageSettingsAsync() => await Launcher.LaunchUriAsync(SystemSettings.Language);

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
        MonthlySpend spent;
        try
        {
            spent = await analysis.GetMonthlySpendAsync();
        }
        finally
        {
            IsLoadingSpend = false;
        }

        SpendText = settings.Current.MonthlyLimitMicroUsd is long limit ? Texts.SpendWithLimit(spent, limit) : Texts.SpendValue(spent);
        LimitWarning = spent.IsNearLimit(settings.Current.MonthlyLimitMicroUsd) ? Texts.NearLimitWarning : string.Empty;
        ShowStartupState((await StartupTask.GetAsync(StartupTaskId)).State);
    }

    [RelayCommand]
    private void AddProvider()
    {
        ProviderRowViewModel row = ProviderRowViewModel.CreateDefault(catalog, keys, settings);
        row.IsExpanded = true;
        Track(row);
        Providers.Add(row);
        PersistProviders();
    }

    [RelayCommand]
    private void RemoveProvider(ProviderRowViewModel row)
    {
        row.PropertyChanged -= OnProviderRowChanged;
        row.KeyChanged -= OnProviderKeyChanged;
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

    private void Track(ProviderRowViewModel row)
    {
        row.PropertyChanged += OnProviderRowChanged;
        row.KeyChanged += OnProviderKeyChanged;
    }

    // Cached clients hold the old key, so a changed or removed key takes effect at once.
    private void OnProviderKeyChanged(object? sender, EventArgs e) => clients.Reset();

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

        // Rows without a model yet are kept too, so a key saved for them still has a row that can remove it (D70).
        List<ProviderSetting> saved = Providers.Select(p => p.ToSetting()).ToList();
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

    partial void OnTriggerIndexChanged(int value) => Save(s => s.Trigger = Choices.ValueAt(Triggers, value, s.Trigger));

    partial void OnAutoPronounceChanged(bool value) => Save(s => s.AutoPronounce = value);

    partial void OnLevelIndexChanged(int value) => Save(s => s.Level = Choices.ValueAt(Levels, value, s.Level));

    partial void OnConversationChanged(bool value) => SaveGoals();

    partial void OnWorkReadingChanged(bool value) => SaveGoals();

    partial void OnExamsChanged(bool value) => SaveGoals();

    partial void OnBasicsChanged(bool value) => SaveGoals();

    partial void OnAccentIndexChanged(int value)
    {
        Save(s => s.DefaultAccent = Choices.ValueAt(Accents, value, s.DefaultAccent));
        OnPropertyChanged(nameof(ListeningDescription));
    }

    partial void OnListeningQuestionsChanged(bool value) => Save(s => s.ListeningQuestions = value);

    partial void OnSpeakingQuestionsChanged(bool value) => Save(s => s.SpeakingQuestions = value);

    partial void OnThemeIndexChanged(int value) => Save(s => s.Theme = Choices.ValueAt(Themes, value, s.Theme));

    partial void OnRetentionPercentChanged(double value) =>
        Save(s => s.DesiredRetention = new ReviewOptions(Math.Round(value) / PercentPerShare, s.NewItemsPerDay).DesiredRetention);

    partial void OnNewItemsPerDayChanged(double value)
    {
        if (!double.IsNaN(value))
        {
            Save(s => s.NewItemsPerDay = new ReviewOptions(s.DesiredRetention, (int)Math.Round(value)).NewItemsPerDay);
        }
    }

    partial void OnMonthlyLimitUsdChanged(double value) =>
        Save(s => s.MonthlyLimitMicroUsd = double.IsNaN(value) || value < 0 ? null : Pricing.ToMicroUsd(Pricing.FromEntry(value)));

    partial void OnStartWithWindowsChanged(bool value)
    {
        OnPropertyChanged(nameof(NeedsStartupWarning));
        ApplyStartupChange(value);
    }

    private void ApplyStartupChange(bool value)
    {
        if (!loading)
        {
            ApplyStartupAsync(value).Forget();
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
        LearningGoals goals = GoalChoices.Combine(Conversation, WorkReading, Exams, Basics);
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
            string name = ProcessRules.Normalize(app.ProcessName);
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