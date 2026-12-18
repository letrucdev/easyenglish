using EasyEnglish.App.Notifications;

using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;

namespace EasyEnglish.App;

// Single-instance entry point, following
// https://learn.microsoft.com/windows/apps/windows-app-sdk/applifecycle/applifecycle-single-instance
public static class Program
{
    private const string InstanceKey = "EasyEnglish.Main";

    [STAThread]
    public static int Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        if (RedirectedToRunningInstance())
        {
            return 0;
        }

        Application.Start(callback =>
        {
            DispatcherQueueSynchronizationContext context = new(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            _ = new App();
        });
        return 0;
    }

    private static bool RedirectedToRunningInstance()
    {
        AppInstance keyInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
        // Before anything reads the activation, in every instance (D68, D85): a notification click may have started
        // this process, and reading it first crashes (https://github.com/microsoft/WindowsAppSDK/issues/2961).
        NotificationActivation.Register();
        if (keyInstance.IsCurrent)
        {
            NotificationActivation.ReadLaunchActivation();
            return false;
        }

        AppActivationArguments arguments = AppInstance.GetCurrent().GetActivatedEventArgs();
        RedirectActivation(arguments, keyInstance);
        return true;
    }

    // The redirect must not block the STA thread without pumping COM, hence the event plus CoWaitForMultipleObjects.
    private static unsafe void RedirectActivation(AppActivationArguments arguments, AppInstance keyInstance)
    {
        using Microsoft.Win32.SafeHandles.SafeFileHandle redirected = PInvoke.CreateEvent(null, true, false, null);
        _ = Task.Run(() =>
        {
            try
            {
                keyInstance.RedirectActivationToAsync(arguments).AsTask().Wait();
            }
            finally
            {
                // A failed redirect must still let this second instance exit instead of waiting forever.
                PInvoke.SetEvent(redirected);
            }
        });

        HANDLE handle = (HANDLE)redirected.DangerousGetHandle();
        _ = PInvoke.CoWaitForMultipleObjects((uint)CWMO_FLAGS.CWMO_DEFAULT, PInvoke.INFINITE, [handle], out _);
    }
}