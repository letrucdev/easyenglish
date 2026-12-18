using EasyEnglish.Core.Capture;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

using Windows.Graphics;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;
using Windows.Win32.UI.WindowsAndMessaging;

using WinRT.Interop;

namespace EasyEnglish.App.Infrastructure;

public static class WindowStyling
{
    private const double BaseDpi = 96.0;

    // A borderless, always-on-top tool window that stays out of Alt+Tab; optionally never takes focus.
    public static unsafe void MakeFloating(Window window, bool takesFocus)
    {
        ArgumentNullException.ThrowIfNull(window);
        OverlappedPresenter presenter = OverlappedPresenter.CreateForToolWindow();
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.SetBorderAndTitleBar(false, false);
        window.AppWindow.SetPresenter(presenter);
        window.AppWindow.IsShownInSwitchers = false;

        HWND hwnd = Handle(window);
        nint style = PInvoke.GetWindowLongPtr(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        style |= (nint)WINDOW_EX_STYLE.WS_EX_TOOLWINDOW;
        if (!takesFocus)
        {
            style |= (nint)WINDOW_EX_STYLE.WS_EX_NOACTIVATE;
        }

        PInvoke.SetWindowLongPtr(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, style);

        DWM_WINDOW_CORNER_PREFERENCE corners = DWM_WINDOW_CORNER_PREFERENCE.DWMWCP_ROUND;
        PInvoke.DwmSetWindowAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE, &corners, sizeof(DWM_WINDOW_CORNER_PREFERENCE));

        // Windows 11 draws a light 1px frame around borderless windows; the floating windows go without it (owner's request).
        uint noBorder = PInvoke.DWMWA_COLOR_NONE;
        PInvoke.DwmSetWindowAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_BORDER_COLOR, &noBorder, sizeof(uint));
    }

    public static double Scale(Window window) => PInvoke.GetDpiForWindow(Handle(window)) / BaseDpi;

    // The scale of the monitor under a screen point, so a window can be sized for the monitor it is about to move to.
    public static double ScaleAt(ScreenPoint point)
    {
        HMONITOR monitor = PInvoke.MonitorFromPoint(new System.Drawing.Point(point.X, point.Y), MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        return PInvoke.GetDpiForMonitor(monitor, MONITOR_DPI_TYPE.MDT_EFFECTIVE_DPI, out uint dpiX, out _).Succeeded ? dpiX / BaseDpi : 1;
    }

    // Places the window below-right of the cursor, flipping to the other side when it would leave the work area.
    public static void PlaceNear(Window window, ScreenPoint cursor, double widthDip, double heightDip, double offsetDip)
    {
        ArgumentNullException.ThrowIfNull(window);
        double scale = ScaleAt(cursor);
        int width = (int)Math.Ceiling(widthDip * scale);
        int height = (int)Math.Ceiling(heightDip * scale);
        int offset = (int)Math.Ceiling(offsetDip * scale);

        RectInt32 work = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest).WorkArea;
        int x = cursor.X + offset;
        int y = cursor.Y + offset;
        if (x + width > work.X + work.Width)
        {
            x = Math.Max(work.X, cursor.X - offset - width);
        }

        if (y + height > work.Y + work.Height)
        {
            y = Math.Max(work.Y, cursor.Y - offset - height);
        }

        window.AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    public static double WorkAreaHeightDip(ScreenPoint cursor) =>
        DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest).WorkArea.Height / ScaleAt(cursor);

    private static HWND Handle(Window window) => (HWND)WindowNative.GetWindowHandle(window);
}