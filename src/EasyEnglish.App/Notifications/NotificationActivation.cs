using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;

namespace EasyEnglish.App.Notifications;

// Receives notification clicks from the moment the process becomes the main instance (D68). The click handler is
// attached before Register(), and Register() runs before the activation is read, as the Windows App SDK requires
// (https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.appnotificationmanager.register,
// issue https://github.com/microsoft/WindowsAppSDK/issues/2961). Clicks that arrive before the app is ready wait.
public static class NotificationActivation
{
    // The COM server argument in Package.appxmanifest; Windows starts the process with it for a notification click.
    private const string ComActivationArgument = "----AppNotificationActivated:";

    private static readonly Lock Gate = new();
    private static readonly List<NotificationClick> Pending = [];
    private static Action<NotificationClick>? handler;

    public static bool IsRegistered { get; private set; }

    // Why Register() failed, logged once the app has a logger; reminders are then not shown.
    public static Exception? RegistrationError { get; private set; }

    // True when Windows started this process for a notification click: the app then stays in the tray.
    public static bool StartedByNotification { get; private set; }

    public static void Register()
    {
        try
        {
            AppNotificationManager.Default.NotificationInvoked += (_, args) => Deliver(NotificationClick.From(args));
            AppNotificationManager.Default.Register();
            IsRegistered = true;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            // Without notifications the app still works; the error is logged when the app starts.
            RegistrationError = ex;
            IsRegistered = false;
        }
    }

    public static void ReadLaunchActivation()
    {
        AppActivationArguments arguments = AppInstance.GetCurrent().GetActivatedEventArgs();
        if (arguments.Kind == ExtendedActivationKind.AppNotification && arguments.Data is AppNotificationActivatedEventArgs click)
        {
            StartedByNotification = true;
            Deliver(NotificationClick.From(click));
        }
        else if (arguments.Kind == ExtendedActivationKind.Launch && Environment.GetCommandLineArgs().Any(a => a.Contains(ComActivationArgument, StringComparison.Ordinal)))
        {
            // A cold start from a click can be reported as Launch; the click itself then comes through NotificationInvoked.
            // https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-quickstart
            StartedByNotification = true;
        }
    }

    // Called once the app can handle clicks; pending clicks are handed over in order.
    public static void Connect(Action<NotificationClick> onClick)
    {
        NotificationClick[] waiting;
        lock (Gate)
        {
            handler = onClick;
            waiting = [.. Pending];
            Pending.Clear();
        }

        foreach (NotificationClick click in waiting)
        {
            onClick(click);
        }
    }

    public static void Unregister()
    {
        if (IsRegistered)
        {
            AppNotificationManager.Default.Unregister();
            IsRegistered = false;
        }
    }

    private static void Deliver(NotificationClick click)
    {
        Action<NotificationClick>? target;
        lock (Gate)
        {
            target = handler;
            if (target is null)
            {
                Pending.Add(click);
                return;
            }
        }

        target(click);
    }
}

// The arguments and typed text of one click, copied out of the WinRT event arguments.
public sealed record NotificationClick(IReadOnlyDictionary<string, string> Arguments, IReadOnlyDictionary<string, string> UserInput)
{
    public static NotificationClick From(AppNotificationActivatedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return new NotificationClick(
            args.Arguments.ToDictionary(p => p.Key, p => p.Value),
            args.UserInput.ToDictionary(p => p.Key, p => p.Value));
    }

    public string? Get(string key) => Arguments.GetValueOrDefault(key);
}