using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;

namespace EasyEnglish.App.Notifications;

// Receives notification clicks from the moment the process becomes the main instance (D68). The click handler is
// attached before Register(), and Register() runs before the activation is read, as the Windows App SDK requires
// (https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.appnotificationmanager.register,
// issue https://github.com/microsoft/WindowsAppSDK/issues/2961). Clicks that arrive before the app is ready wait.
public static class NotificationActivation
{
    private static readonly Lock Gate = new();
    private static readonly List<NotificationClick> Pending = [];
    private static Action<NotificationClick>? handler;

    public static bool IsRegistered { get; private set; }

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
            // Without notifications the app still works; reminders are then not shown.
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