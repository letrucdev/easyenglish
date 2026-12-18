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
using EasyEnglish.Core.Terms;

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
    private static DispatcherQueue dispatcher = null!;
    private static bool servicesStarted;

    public App()
    {
        // The theme is set per window by ThemeService, so it can change while the app runs (D99).
        Services = ConfigureServices();
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    public static IServiceProvider Services { get; private set; } = null!;

    public static bool IsExiting { get; private set; }

    public static bool TermsAccepted => TermsOfUse.IsAccepted(Services.GetRequiredService<SettingsStore>().Current.AcceptedTermsVersion);

    public static void ShowMainWindow(Type page)
    {
        mainWindow ??= new MainWindow();

        // Until onboarding is finished and the terms agreed to, the window keeps showing them.
        if (Services.GetRequiredService<SettingsStore>().Current.OnboardingCompleted && TermsAccepted)
        {
            mainWindow.Navigate(page);
        }

        mainWindow.AppWindow.Show();
        mainWindow.Activate();
    }

    public static void FinishOnboarding() => ShowMainWindow(typeof(HomePage));

    public static void OnTermsAccepted() => StartServicesAsync().Forget();

    // Queued, so it runs after the click that asked for it: a button pressed through UI Automation (Narrator, UI tests)
    // is an input-synchronous call, inside which the COM calls of the shutdown fail with RPC_E_CANTCALLOUT_ININPUTSYNCCALL.
    public static void ExitApp() => dispatcher.TryEnqueue(Shutdown);

    private static void Shutdown()
    {
        // Two "Thoát" presses, or closing the window during the terms dialog, can queue it twice.
        if (IsExiting)
        {
            return;
        }

        // Lets the windows close instead of hiding themselves (see MainWindow and PopupWindow).
        IsExiting = true;
        if (servicesStarted)
        {
            Services.GetRequiredService<TrayIconHost>().Dispose();
            Services.GetRequiredService<SelectionCaptureService>().Dispose();
            Services.GetRequiredService<ReminderHost>().Dispose();
            Services.GetRequiredService<PopupCoordinator>().CloseWindows();
        }

        mainWindow?.Close();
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

        dispatcher = DispatcherQueue.GetForCurrentThread();
        AppInstance current = AppInstance.GetCurrent();
        current.Activated += (_, _) => dispatcher.TryEnqueue(() => ShowMainWindow(typeof(HomePage)));

        SettingsStore settings = Services.GetRequiredService<SettingsStore>();
        if (!settings.Current.OnboardingCompleted)
        {
            // The welcome step asks for the terms; nothing is captured or sent before the user agrees (D113).
            if (TermsAccepted)
            {
                await StartServicesAsync();
            }

            mainWindow ??= new MainWindow();
            mainWindow.ShowOnboarding();
            mainWindow.Activate();
        }
        else if (!TermsAccepted)
        {
            // Onboarding was finished before D113, or the terms changed since the user agreed.
            mainWindow ??= new MainWindow();
            mainWindow.Activate();
            if (!await mainWindow.AskTermsAsync())
            {
                ExitApp();
                return;
            }

            settings.Update(s => s.AcceptedTermsVersion = TermsOfUse.CurrentVersion);
            await StartServicesAsync();
            ShowMainWindow(typeof(HomePage));
        }
        else
        {
            await StartServicesAsync();
            bool startedWithWindows = current.GetActivatedEventArgs().Kind == ExtendedActivationKind.StartupTask;
            if (!startedWithWindows && !NotificationActivation.StartedByNotification)
            {
                ShowMainWindow(typeof(HomePage));
            }
        }
    }

    // Capture, the hotkey, the tray icon, reminders and notification clicks: only once the terms are agreed to.
    private static async Task StartServicesAsync()
    {
        if (servicesStarted)
        {
            return;
        }

        servicesStarted = true;
        Services.GetRequiredService<TrayIconHost>().Create();
        await Services.GetRequiredService<DueCount>().RefreshAsync();
        if (IsExiting)
        {
            return;
        }

        Services.GetRequiredService<PopupCoordinator>().Start();
        SelectionCaptureService capture = Services.GetRequiredService<SelectionCaptureService>();
        await capture.StartAsync(dispatcher);
        if (IsExiting)
        {
            // "Thoát" was pressed while capture was starting: Shutdown disposed it before the hook existed.
            capture.Dispose();
            return;
        }

        ReviewNotifications notifications = Services.GetRequiredService<ReviewNotifications>();
        NotificationActivation.Connect(click => dispatcher.TryEnqueue(() => notifications.HandleAsync(click).Forget()));
        Services.GetRequiredService<ReminderHost>().Start(dispatcher);
    }

    private static ServiceProvider ConfigureServices()
    {
        ServiceCollection services = new();
        services.AddLogging(logging => logging.AddProvider(new FileLoggerProvider(AppPaths.LogFile)));
        services.AddSingleton(TimeProvider.System);
        services.AddDbContextFactory<EasyEnglishDbContext>(options => options.UseSqlite($"Data Source={AppPaths.DatabaseFile}"));

        services.AddSingleton<SettingsStore>();
        services.AddSingleton<ThemeService>();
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
        services.AddSingleton<ClipboardSelectionReader>();
        services.AddSingleton<SelectionCaptureService>();
        services.AddSingleton<SpeechService>();
        services.AddSingleton<PopupCoordinator>();
        services.AddSingleton<DueCount>();
        services.AddSingleton<TrayIconHost>();
        services.AddSingleton<ReminderStateStore>();
        services.AddSingleton<ReviewNotifications>();
        services.AddSingleton<ReminderHost>();

        services.AddTransient<WordPopupViewModel>();
        services.AddTransient<SentencePopupViewModel>();
        services.AddTransient<ParagraphPopupViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<MemoryHookViewModel>();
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