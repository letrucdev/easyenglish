using System.Runtime.InteropServices;

using EasyEnglish.App.Infrastructure;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.Widgets.Providers;

using Windows.Win32;
using Windows.Win32.System.Com;

using WinRT;

namespace EasyEnglish.App.Widgets;

// Serves the widget provider from this process as an out-of-process COM server (D121), as the Windows App SDK sample
// does from a console app: https://github.com/microsoft/WindowsAppSDK-Samples/tree/main/Samples/Widgets/cs-console-packaged
// When the board started the app only for its widgets, the process ends once no widget has been shown for IdleExit.
public sealed partial class WidgetProviderHost(WordOfTheDayProvider provider, DueCount dueCount, ILogger<WidgetProviderHost> logger) : IDisposable
{
    // The argument the manifest's com:ExeServer passes when the board starts the app.
    public const string ComServerArgument = "-RegisterProcessAsComServer";

    private static readonly TimeSpan IdleExit = TimeSpan.FromMinutes(1);

    private uint cookie;
    private DispatcherQueueTimer? idleTimer;

    public static bool StartedForWidgets => Environment.GetCommandLineArgs().Contains(ComServerArgument, StringComparer.OrdinalIgnoreCase);

    public void Register(EventHandler openRequested)
    {
        provider.RecoverWidgets();
        provider.OpenRequested += openRequested;
        dueCount.Changed += (_, _) => provider.RefreshAllAsync().Forget();
        try
        {
            // From a thread-pool (MTA) thread, so the board's calls never wait for the UI thread.
            Task.Run(RegisterClassObject).Wait();
        }
        catch (AggregateException exception)
        {
            // Any failure leaves the widget empty but must not stop the app from starting.
            LogRegistrationFailed(exception.InnerException ?? exception);
        }
    }

    // D124: called in the widget-only process before Register, so no Activate from the board is missed; the timer runs
    // while no widget is shown.
    public void ExitWhenIdle(DispatcherQueue dispatcher, Action exit)
    {
        idleTimer = dispatcher.CreateTimer();
        idleTimer.Interval = IdleExit;
        idleTimer.IsRepeating = false;
        idleTimer.Tick += (_, _) => exit();
        provider.ActiveCountChanged += (_, _) => dispatcher.TryEnqueue(UpdateIdleTimer);
        UpdateIdleTimer();
    }

    // Reads the count when it runs, as queued changes may arrive out of order.
    private void UpdateIdleTimer()
    {
        if (idleTimer is null)
        {
            return;
        }

        if (provider.ActiveCount == 0)
        {
            idleTimer.Start();
        }
        else
        {
            idleTimer.Stop();
        }
    }

    // The app is now running in full: it no longer ends when the widgets are hidden.
    public void StayRunning()
    {
        idleTimer?.Stop();
        idleTimer = null;
    }

    public void Dispose()
    {
        if (cookie != 0)
        {
            _ = PInvoke.CoRevokeClassObject(cookie);
            cookie = 0;
        }
    }

    private void RegisterClassObject()
    {
        PInvoke.CoRegisterClassObject(
            typeof(WordOfTheDayProvider).GUID,
            new ProviderFactory(provider),
            CLSCTX.CLSCTX_LOCAL_SERVER,
            REGCLS.REGCLS_MULTIPLEUSE,
            out cookie).ThrowOnFailure();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The widget provider could not be registered; the widget stays empty.")]
    private partial void LogRegistrationFailed(Exception exception);

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("00000001-0000-0000-C000-000000000046")]
    private interface IClassFactory
    {
        [PreserveSig]
        int CreateInstance(IntPtr outer, ref Guid riid, out IntPtr instance);

        [PreserveSig]
        int LockServer([MarshalAs(UnmanagedType.Bool)] bool lockServer);
    }

    // Hands the one provider to every board request, as whatever interface the board asks for.
    [ComVisible(true)]
    private sealed class ProviderFactory(WordOfTheDayProvider provider) : IClassFactory
    {
        private const int ClassNoAggregation = unchecked((int)0x80040110);

        public int CreateInstance(IntPtr outer, ref Guid riid, out IntPtr instance)
        {
            instance = IntPtr.Zero;
            if (outer != IntPtr.Zero)
            {
                return ClassNoAggregation;
            }

            IntPtr unknown = MarshalInspectable<IWidgetProvider>.FromManaged(provider);
            try
            {
                return Marshal.QueryInterface(unknown, in riid, out instance);
            }
            finally
            {
                Marshal.Release(unknown);
            }
        }

        public int LockServer(bool lockServer) => 0;
    }
}