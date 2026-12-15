using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace EasyEnglish.App.Capture;

public static class ForegroundApp
{
    private const int MaxPathLength = 1024;

    // QueryFullProcessImageName with limited query rights also works for elevated processes.
    public static unsafe string? ProcessName()
    {
        HWND window = PInvoke.GetForegroundWindow();
        if (window.IsNull)
        {
            return null;
        }

        uint processId;
        _ = PInvoke.GetWindowThreadProcessId(window, &processId);
        if (processId == 0)
        {
            return null;
        }

        using Microsoft.Win32.SafeHandles.SafeFileHandle process = PInvoke.OpenProcess_SafeHandle(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process.IsInvalid)
        {
            return null;
        }

        Span<char> buffer = stackalloc char[MaxPathLength];
        uint length = (uint)buffer.Length;
        if (!PInvoke.QueryFullProcessImageName(process, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref length))
        {
            return null;
        }

        return Path.GetFileNameWithoutExtension(new string(buffer[..(int)length]));
    }
}