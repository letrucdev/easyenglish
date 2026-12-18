using System.Diagnostics;

using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

using Windows.UI.ViewManagement;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

using WinRT.Interop;

namespace EasyEnglish.App.Infrastructure;

// Fades a floating window in and out through its layered-window alpha, so the acrylic backdrop fades with the content (D69).
// A shown window stays transparent until XAML has drawn its new content: Windows would otherwise flash the last frame
// it drew before it was hidden, at the old size.
public sealed class WindowFade
{
    private const byte Transparent = 0;
    private const byte Opaque = byte.MaxValue;

    private static readonly TimeSpan FadeInDuration = TimeSpan.FromMilliseconds(160);
    private static readonly TimeSpan FadeOutDuration = TimeSpan.FromMilliseconds(110);

    // XAML raises Rendering and Rendered only for frames it draws, so a timer paces the fade instead.
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(8);

    // When the new content needs no new frame, Rendered never comes; the fade starts after this anyway.
    private static readonly TimeSpan MaxWaitForFrame = TimeSpan.FromMilliseconds(120);

    private readonly Window window;
    private readonly HWND hwnd;
    private readonly DispatcherQueueTimer timer;
    private readonly UISettings systemSettings = new();
    private readonly Stopwatch clock = new();
    // Quick at first, settling gently, as Fluent motion does for things entering and leaving; the platform's own curve.
    private readonly CubicEase easing = new() { EasingMode = EasingMode.EaseOut };
    private byte alpha = Opaque;
    private byte startAlpha;
    private byte targetAlpha;
    private TimeSpan duration;
    private bool waitingForFrame;
    private Action? completed;

    public WindowFade(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        this.window = window;
        hwnd = (HWND)WindowNative.GetWindowHandle(window);
        nint style = PInvoke.GetWindowLongPtr(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        PInvoke.SetWindowLongPtr(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, style | (nint)WINDOW_EX_STYLE.WS_EX_LAYERED);
        SetAlpha(Opaque);
        timer = window.DispatcherQueue.CreateTimer();
        timer.Interval = Tick;
        timer.IsRepeating = true;
        timer.Tick += OnTick;
    }

    public bool IsHiding => timer.IsRunning && targetAlpha == Transparent;

    // Runs show and fades the window in once its content is drawn. A window already on screen is shown as it is,
    // unless restart is set: then it turns transparent first, so a move to a new place never shows on screen.
    public void Show(Action show, bool restart = false)
    {
        ArgumentNullException.ThrowIfNull(show);
        if (window.AppWindow.IsVisible && !IsHiding && !restart)
        {
            show();
            return;
        }

        Stop();
        SetAlpha(Transparent);
        waitingForFrame = true;
        CompositionTarget.Rendered += OnRendered;
        show();
        Start(Opaque, FadeInDuration, whenDone: null);
    }

    // Fades the window out and then runs hide, which hides it; a Show before the end cancels hide.
    public void Hide(Action hide)
    {
        ArgumentNullException.ThrowIfNull(hide);
        if (IsHiding)
        {
            completed = hide;
            return;
        }

        Stop();
        if (!window.AppWindow.IsVisible)
        {
            hide();
            return;
        }

        Start(Transparent, FadeOutDuration, hide);
    }

    private void Start(byte target, TimeSpan length, Action? whenDone)
    {
        startAlpha = alpha;
        targetAlpha = target;
        // Windows' "Animation effects" setting turns the fade off; the wait for the first frame stays.
        duration = systemSettings.AnimationsEnabled ? length : TimeSpan.Zero;
        completed = whenDone;
        clock.Restart();
        timer.Start();
    }

    private void Stop()
    {
        timer.Stop();
        CompositionTarget.Rendered -= OnRendered;
        waitingForFrame = false;
        completed = null;
    }

    private void OnRendered(object? sender, RenderedEventArgs e)
    {
        CompositionTarget.Rendered -= OnRendered;
        waitingForFrame = false;
        clock.Restart();
    }

    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        if (waitingForFrame)
        {
            if (clock.Elapsed < MaxWaitForFrame)
            {
                return;
            }

            CompositionTarget.Rendered -= OnRendered;
            waitingForFrame = false;
            clock.Restart();
        }

        double progress = duration == TimeSpan.Zero ? 1 : Math.Min(1, clock.Elapsed / duration);
        SetAlpha((byte)Math.Round(startAlpha + ((targetAlpha - startAlpha) * easing.Ease(progress))));
        if (progress < 1)
        {
            return;
        }

        Action? done = completed;
        Stop();
        done?.Invoke();
    }


    private void SetAlpha(byte value)
    {
        alpha = value;
        PInvoke.SetLayeredWindowAttributes(hwnd, new COLORREF(0), value, LAYERED_WINDOW_ATTRIBUTES_FLAGS.LWA_ALPHA);
    }
}