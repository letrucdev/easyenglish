using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace EasyEnglish.App.Capture;

public static class ForegroundApp
{
    private const int MaxPathLength = 1024;

    public static nint Window() => PInvoke.GetForegroundWindow();

    public static bool IsInFront(nint window) => window != 0 && PInvoke.GetForegroundWindow() == (HWND)window;

    public static string? ProcessName(nint window)
    {
        uint processId = ProcessId(window);
        string? path = processId == 0 ? null : ImagePath(processId);
        return path is null ? null : Path.GetFileNameWithoutExtension(path);
    }

    // The process that owns a window; 0 when the window is gone.
    public static unsafe uint ProcessId(nint window)
    {
        uint processId = 0;
        if (window != 0)
        {
            _ = PInvoke.GetWindowThreadProcessId((HWND)window, &processId);
        }

        return processId;
    }

    // QueryFullProcessImageName with limited query rights also works for elevated processes.
    public static string? ImagePath(uint processId)
    {
        using Microsoft.Win32.SafeHandles.SafeFileHandle process = PInvoke.OpenProcess_SafeHandle(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process.IsInvalid)
        {
            return null;
        }

        Span<char> buffer = stackalloc char[MaxPathLength];
        uint length = (uint)buffer.Length;
        return PInvoke.QueryFullProcessImageName(process, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref length)
            ? new string(buffer[..(int)length])
            : null;
    }
}