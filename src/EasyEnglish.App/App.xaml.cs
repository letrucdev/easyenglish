using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Notifications;
using EasyEnglish.App.Pages;
using EasyEnglish.App.Popup;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.App.ViewModels;
using EasyEnglish.Core.Ai;

using EasyEnglish.Core.Data;
using EasyEnglish.Core.Dictionary;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace EasyEnglish.App;

public partial class App : Application
{
    private static MainWindow? mainWindow;

    public App()
    {
        Services = ConfigureServices();
        AppTheme theme = Services.GetRequiredService<SettingsStore>().Current.Theme;
        if (theme != AppTheme.System)
        {
            RequestedTheme = theme == AppTheme.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
        }

        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    public static IServiceProvider Services { get; private set; } = null!;

    public static void ShowMainWindow(Type page)
    {
        mainWindow ??= new MainWindow();
        mainWindow.Navigate(page);
        mainWindow.AppWindow.Show();
        mainWindow.Activate();
    }

    public static void FinishOnboarding() => ShowMainWindow(typeof(HomePage));

    // Updates the count of items to review on the navigation badge and in the tray (D25).
    public static async Task RefreshDueCountAsync()
    {
        ReviewCounts counts = await Services.GetRequiredService<ReviewService>().GetCountsAsync();
        mainWindow?.SetDueCount(counts.Total);
        Services.GetRequiredService<TrayIconHost>().SetDueCount(counts.Total);
    }

    public static void ExitApp()
    {
        Services.GetRequiredService<TrayIconHost>().Dispose();
        Services.GetRequiredService<SelectionCaptureService>().Dispose();
        Services.GetRequiredService<ReminderHost>().Dispose();
        NotificationActivation.Unregister();
        Current.Exit();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        MigrateDatabase();
        if (NotificationActivation.RegistrationError is Exception registration)
        {
            LogNotificationsUnavailable(Services.GetRequiredService<ILogger<App>>(), registration);
        }

        DispatcherQueue dispatcher = DispatcherQueue.GetForCurrentThread();
        Services.GetRequiredService<TrayIconHost>().Create();
        await RefreshDueCountAsync();
        Services.GetRequiredService<PopupCoordinator>().Start();
        await Services.GetRequiredService<SelectionCaptureService>().StartAsync(dispatcher);

        ReviewNotifications notifications = Services.GetRequiredService<ReviewNotifications>();
        NotificationActivation.Connect(click => dispatcher.TryEnqueue(async () => await notifications.HandleAsync(click)));
        Services.GetRequiredService<ReminderHost>().Start(dispatcher);

        AppInstance current = AppInstance.GetCurrent();
        current.Activated += (_, _) => dispatcher.TryEnqueue(() => ShowMainWindow(typeof(HomePage)));

        bool startedWithWindows = current.GetActivatedEventArgs().Kind == ExtendedActivationKind.StartupTask;
        if (!Services.GetRequiredService<SettingsStore>().Current.OnboardingCompleted)
        {
            mainWindow ??= new MainWindow();
            mainWindow.ShowOnboarding();
            mainWindow.Activate();
        }
        else if (!startedWithWindows && !NotificationActivation.StartedByNotification)
        {
            ShowMainWindow(typeof(HomePage));
        }
    }

    private static ServiceProvider ConfigureServices()
    {
        ServiceCollection services = new();
        services.AddLogging(logging => logging.AddProvider(new FileLoggerProvider(AppPaths.LogFile)));
        services.AddSingleton(TimeProvider.System);
        services.AddDbContextFactory<EasyEnglishDbContext>(options => options.UseSqlite($"Data Source={AppPaths.DatabaseFile}"));

        services.AddSingleton<SettingsStore>();
        services.AddSingleton(new DpapiKeyStore(AppPaths.KeysFolder));
        services.AddSingleton<IApiKeyStore>(provider => provider.GetRequiredService<DpapiKeyStore>());
        services.AddSingleton<IAiConfigurationSource, AiConfigurationSource>();
        services.AddSingleton<IChatClientFactory, SdkChatClientFactory>();
        services.AddSingleton<AnalysisService>();
        services.AddSingleton<IReviewOptionsSource, ReviewOptionsSource>();
        services.AddSingleton<NotebookService>();
        services.AddSingleton<ReviewService>();
        services.AddSingleton<NotebookTransfer>();
        services.AddSingleton<WeeklyReportService>();
        services.AddSingleton(new DictionaryService(AppPaths.DictionaryFile));
        services.AddSingleton<IModelCatalog, ModelCatalog>();

        services.AddSingleton<NativeInputThread>();
        services.AddSingleton<UiaSelectionReader>();
        services.AddSingleton<SelectionCaptureService>();
        services.AddSingleton<SpeechService>();
        services.AddSingleton<PopupCoordinator>();
        services.AddSingleton<TrayIconHost>();
        services.AddSingleton<ReminderStateStore>();
        services.AddSingleton<ReviewNotifications>();
        services.AddSingleton<ReminderHost>();

        services.AddTransient<WordPopupViewModel>();
        services.AddTransient<SentencePopupViewModel>();
        services.AddTransient<ParagraphPopupViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<NotebookViewModel>();
        services.AddTransient<ReviewViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<RemindersViewModel>();
        services.AddTransient<OnboardingViewModel>();
        return services.BuildServiceProvider();
    }

    private static void MigrateDatabase()
    {
        Directory.CreateDirectory(AppPaths.DataFolder);
        using EasyEnglishDbContext db = Services.GetRequiredService<IDbContextFactory<EasyEnglishDbContext>>().CreateDbContext();
        db.Database.Migrate();
    }

    // Page handlers (async void) end here. A failed database or file access leaves the app usable, so it is logged and
    // the app keeps running; anything else is logged and still ends the app.
    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        LogUnhandled(Services.GetRequiredService<ILogger<App>>(), e.Message, e.Exception);
        e.Handled = e.Exception is System.Data.Common.DbException or DbUpdateException or IOException or UnauthorizedAccessException;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notifications could not be registered; reminders are not shown.")]
    private static partial void LogNotificationsUnavailable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception: {Message}")]
    private static partial void LogUnhandled(ILogger logger, string message, Exception exception);
}