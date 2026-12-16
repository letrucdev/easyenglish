using EasyEnglish.Core.Capture;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

using Windows.Graphics;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.WindowsAndMessaging;

using WinRT.Interop;

namespace EasyEnglish.App.Infrastructure;

public static class WindowStyling
{
    private const double BaseDpi = 96.0;

    // DWMWA_COLOR_NONE: https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute
    private const uint DwmColorNone = 0xFFFFFFFE;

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
        uint noBorder = DwmColorNone;
        PInvoke.DwmSetWindowAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_BORDER_COLOR, &noBorder, sizeof(uint));
    }

    public static double Scale(Window window) => PInvoke.GetDpiForWindow(Handle(window)) / BaseDpi;

    // Places the window below-right of the cursor, flipping to the other side when it would leave the work area.
    public static void PlaceNear(Window window, ScreenPoint cursor, double widthDip, double heightDip, double offsetDip)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.AppWindow.Move(new PointInt32(cursor.X, cursor.Y));
        double scale = Scale(window);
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

    public static double WorkAreaHeightDip(Window window, ScreenPoint cursor) =>
        DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest).WorkArea.Height / Scale(window);

    private static HWND Handle(Window window) => (HWND)WindowNative.GetWindowHandle(window);
}