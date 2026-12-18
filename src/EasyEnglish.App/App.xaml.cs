using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Notifications;
using EasyEnglish.App.Pages;
using EasyEnglish.App.Popup;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.App.ViewModels;
using EasyEnglish.App.Widgets;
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
    private static bool widgetOnly;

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

    public static void OnTermsAccepted()
    {
        StartServicesAsync().Forget();
        Services.GetRequiredService<WordOfTheDayProvider>().RefreshAllAsync().Forget();
    }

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

        Services.GetRequiredService<WidgetProviderHost>().Dispose();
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
        current.Activated += (_, e) => dispatcher.TryEnqueue(() => OnActivatedAgain(e));

        // Registered in every run, so the board reaches a running app instead of starting another process (D121).
        WidgetProviderHost widgets = Services.GetRequiredService<WidgetProviderHost>();
        if (WidgetProviderHost.StartedForWidgets)
        {
            // D124: started by the Widgets board only: no window, tray, capture or reminders until the user opens it.
            widgetOnly = true;
            widgets.ExitWhenIdle(dispatcher, ExitApp);
            NotificationActivation.Connect(click => dispatcher.TryEnqueue(() => OpenFromNotificationAsync(click).Forget()));
        }

        widgets.Register((_, _) => dispatcher.TryEnqueue(() => OpenFromWidgetAsync().Forget()));
        if (widgetOnly)
        {
            return;
        }

        bool inBackground = current.GetActivatedEventArgs().Kind == ExtendedActivationKind.StartupTask || NotificationActivation.StartedByNotification;
        await StartAsync(showWindow: !inBackground);
    }

    // What a launch does once the app runs in full: onboarding, the terms, or the services and the home page.
    private static async Task StartAsync(bool showWindow)
    {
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
            if (showWindow)
            {
                ShowMainWindow(typeof(HomePage));
            }
        }
    }

    // Another launch was redirected here (start menu, Windows startup, a second copy).
    private static void OnActivatedAgain(AppActivationArguments arguments)
    {
        // A copy the Widgets board started before this process registered its provider: the board reaches this
        // process's provider on its next call, and the app must not open for it (D124).
        if (arguments.Data is Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs launch
            && launch.Arguments.Contains(WidgetProviderHost.ComServerArgument, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        bool startedWithWindows = arguments.Kind == ExtendedActivationKind.StartupTask;
        if (LeaveWidgetOnlyMode())
        {
            StartAsync(showWindow: !startedWithWindows).Forget();
        }
        else if (!startedWithWindows)
        {
            ShowMainWindow(typeof(HomePage));
        }
    }

    // "Ôn ngay" or "Mở EasyEnglish" on the widget.
    private static async Task OpenFromWidgetAsync()
    {
        bool started = LeaveWidgetOnlyMode();
        if (started)
        {
            // Shows onboarding or the terms itself when they are still to do.
            await StartAsync(showWindow: false);
        }

        if (TermsAccepted && Services.GetRequiredService<SettingsStore>().Current.OnboardingCompleted)
        {
            ShowMainWindow(typeof(ReviewPage));
        }
        else if (!started)
        {
            ShowMainWindow(typeof(HomePage));
        }
    }

    // A notification clicked while the app ran only for its widget: it starts in full, then handles the click as a
    // launch by that notification would.
    private static async Task OpenFromNotificationAsync(NotificationClick click)
    {
        if (LeaveWidgetOnlyMode())
        {
            await StartAsync(showWindow: false);
        }

        if (servicesStarted)
        {
            await Services.GetRequiredService<ReviewNotifications>().HandleAsync(click);
        }
    }

    private static bool LeaveWidgetOnlyMode()
    {
        if (!widgetOnly)
        {
            return false;
        }

        widgetOnly = false;
        Services.GetRequiredService<WidgetProviderHost>().StayRunning();
        return true;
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
        services.AddSingleton<WordOfTheDayService>();
        services.AddSingleton<WordOfTheDayProvider>();
        services.AddSingleton<WidgetProviderHost>();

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