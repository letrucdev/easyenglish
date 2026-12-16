using System.Runtime.InteropServices;
using System.Threading.Channels;

using EasyEnglish.Core.Capture;

using Microsoft.Extensions.Logging;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace EasyEnglish.App.Capture;

public enum NativeInputKind
{
    Gesture,
    Hotkey,
    MouseDown,
}

public readonly record struct NativeInput(NativeInputKind Kind, ScreenPoint Point, SelectionGesture Gesture = default);

// Owns the low-level mouse hook and the global hotkey on one dedicated thread with its own message loop,
// as Microsoft recommends for WH_MOUSE_LL (the callback must return within LowLevelHooksTimeout).
public sealed partial class NativeInputThread : IDisposable
{
    private const HOT_KEY_MODIFIERS HotkeyModifiers = HOT_KEY_MODIFIERS.MOD_CONTROL | HOT_KEY_MODIFIERS.MOD_ALT | HOT_KEY_MODIFIERS.MOD_NOREPEAT;
    private const VIRTUAL_KEY HotkeyKey = VIRTUAL_KEY.VK_E;

    // How the keys above are written for the learner (D6, D83).
    public const string HotkeyText = "Ctrl + Alt + E";
    private static readonly TimeSpan StopWait = TimeSpan.FromSeconds(2);

    private const int HotkeyId = 1;


    private readonly Channel<NativeInput> events = Channel.CreateUnbounded<NativeInput>(new UnboundedChannelOptions { SingleReader = true });
    private readonly ILogger<NativeInputThread> logger;
    private readonly HOOKPROC hookProc;
    private readonly Thread thread;
    private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SelectionGestureDetector? detector;
    private uint threadId;

    public NativeInputThread(ILogger<NativeInputThread> logger)
    {
        this.logger = logger;
        hookProc = OnMouseHook;
        thread = new Thread(Run) { IsBackground = true, Name = "EasyEnglish input hook" };
        thread.SetApartmentState(ApartmentState.STA);
    }

    public ChannelReader<NativeInput> Events => events.Reader;

    public bool HotkeyRegistered { get; private set; }

    public Task StartAsync()
    {
        thread.Start();
        return started.Task;
    }

    public void Dispose()
    {
        if (threadId != 0)
        {
            PInvoke.PostThreadMessage(threadId, PInvoke.WM_QUIT, default, default);
            thread.Join(StopWait);
        }

        events.Writer.TryComplete();
    }

    private void Run()
    {
        threadId = PInvoke.GetCurrentThreadId();
        detector = new SelectionGestureDetector(ReadMetrics());

        using UnhookWindowsHookExSafeHandle hook = PInvoke.SetWindowsHookEx(WINDOWS_HOOK_ID.WH_MOUSE_LL, hookProc, PInvoke.GetModuleHandle((string?)null), 0);
        if (hook.IsInvalid)
        {
            LogHookFailed(Marshal.GetLastPInvokeError());
        }

        HotkeyRegistered = PInvoke.RegisterHotKey(HWND.Null, HotkeyId, HotkeyModifiers, (uint)HotkeyKey);
        if (!HotkeyRegistered)
        {
            LogHotkeyFailed(Marshal.GetLastPInvokeError());
        }

        started.TrySetResult();

        while (PInvoke.GetMessage(out MSG message, HWND.Null, 0, 0) > 0)
        {
            if (message.message == PInvoke.WM_HOTKEY && (int)message.wParam.Value == HotkeyId)
            {
                PInvoke.GetCursorPos(out System.Drawing.Point cursor);
                events.Writer.TryWrite(new NativeInput(NativeInputKind.Hotkey, new ScreenPoint(cursor.X, cursor.Y)));
                continue;
            }

            PInvoke.TranslateMessage(message);
            PInvoke.DispatchMessage(message);
        }

        if (HotkeyRegistered)
        {
            PInvoke.UnregisterHotKey(HWND.Null, HotkeyId);
        }
    }

    private unsafe LRESULT OnMouseHook(int code, WPARAM wParam, LPARAM lParam)
    {
        if (code >= 0 && detector is not null)
        {
            MSLLHOOKSTRUCT* info = (MSLLHOOKSTRUCT*)lParam.Value;
            ScreenPoint point = new(info->pt.X, info->pt.Y);
            uint message = (uint)wParam.Value;
            if (message == PInvoke.WM_LBUTTONDOWN)
            {
                detector.OnLeftButtonDown(point, info->time, CursorIsTextBeam());
                events.Writer.TryWrite(new NativeInput(NativeInputKind.MouseDown, point));
            }
            else if (message == PInvoke.WM_LBUTTONUP)
            {
                bool shift = (PInvoke.GetAsyncKeyState((int)VIRTUAL_KEY.VK_SHIFT) & KeyboardState.KeyDownBit) != 0;
                if (detector.OnLeftButtonUp(point, shift) is SelectionGesture gesture)
                {
                    events.Writer.TryWrite(new NativeInput(NativeInputKind.Gesture, point, gesture));
                }
            }
        }

        return PInvoke.CallNextHookEx(HHOOK.Null, code, wParam, lParam);
    }

    private static unsafe bool CursorIsTextBeam()
    {
        CURSORINFO info = new() { cbSize = (uint)sizeof(CURSORINFO) };
        if (!PInvoke.GetCursorInfo(ref info))
        {
            return false;
        }

        HCURSOR beam = PInvoke.LoadCursor(HINSTANCE.Null, PInvoke.IDC_IBEAM);
        return info.hCursor == beam;
    }

    private static GestureMetrics ReadMetrics() => new(
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXDRAG),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYDRAG),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXDOUBLECLK),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYDOUBLECLK),
        PInvoke.GetDoubleClickTime());

    [LoggerMessage(Level = LogLevel.Error, Message = "Installing the mouse hook failed (Win32 error {Error}).")]
    private partial void LogHookFailed(int error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Registering the " + HotkeyText + " hotkey failed (Win32 error {Error}); another app may own it.")]
    private partial void LogHotkeyFailed(int error);
}