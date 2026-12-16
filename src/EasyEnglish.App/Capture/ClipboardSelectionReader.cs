using EasyEnglish.App.Settings;

using Windows.ApplicationModel.DataTransfer;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace EasyEnglish.App.Capture;

// Fallback for apps without UI Automation text support: copy with Ctrl+C, read, then put the previous text back.
// Used only after the user asks for a translation, and never in terminals (decision in docs/assessment-phase-1.md).
public sealed class ClipboardSelectionReader
{
    public static readonly TimeSpan Wait = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan SlowAppWait = TimeSpan.FromMilliseconds(1200);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);

    private const short KeyDownBit = unchecked((short)0x8000);
    private static readonly VIRTUAL_KEY[] ModifiersToRelease = [VIRTUAL_KEY.VK_MENU, VIRTUAL_KEY.VK_SHIFT, VIRTUAL_KEY.VK_LWIN, VIRTUAL_KEY.VK_RWIN];

    // Must run on the UI thread: the WinRT clipboard needs a thread with a dispatcher.
    public static async Task<string?> CopySelectionAsync(CapturedSelection selection, AppSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (!MayCopy(selection, settings))
        {
            return null;
        }

        string processName = selection.ProcessName!;
        DataPackageView before = Clipboard.GetContent();
        bool wasEmpty = before.AvailableFormats.Count == 0;
        string? previousText = before.Contains(StandardDataFormats.Text) ? await before.GetTextAsync() : null;

        uint sequence = PInvoke.GetClipboardSequenceNumber();
        SendCopyShortcut();
        try
        {
            TimeSpan wait = AppRules.Matches(AppRules.SlowClipboardApps, processName) ? SlowAppWait : Wait;
            DateTimeOffset deadline = DateTimeOffset.UtcNow + wait;
            while (PInvoke.GetClipboardSequenceNumber() == sequence)
            {
                if (DateTimeOffset.UtcNow >= deadline)
                {
                    return null;
                }

                await Task.Delay(PollInterval, cancellationToken);
            }

            DataPackageView after = Clipboard.GetContent();
            string? copied = after.Contains(StandardDataFormats.Text) ? await after.GetTextAsync() : null;
            return string.IsNullOrWhiteSpace(copied) ? null : copied;
        }
        finally
        {
            // Whatever happened after the shortcut, a clipboard we changed gets the user's text back.
            if (PInvoke.GetClipboardSequenceNumber() != sequence)
            {
                Restore(previousText, wasEmpty);
            }
        }
    }

    // Ctrl+C goes to the front window, so it must still be the app the selection came from, and that app must still
    // be allowed: not unknown (private, D71), not a terminal, not excluded (D14).
    private static bool MayCopy(CapturedSelection selection, AppSettings settings) =>
        selection.ProcessName is string process
        && !AppRules.Matches(AppRules.NoClipboardFallback, process)
        && !AppRules.IsExcluded(process, settings)
        && ForegroundApp.IsInFront(selection.Window);

    private static void Restore(string? previousText, bool wasEmpty)
    {
        if (previousText is not null)
        {
            DataPackage package = new();
            package.SetText(previousText);
            Clipboard.SetContentWithOptions(package, new ClipboardContentOptions { IsAllowedInHistory = false, IsRoamable = false });
        }
        else if (wasEmpty)
        {
            Clipboard.Clear();
        }

        // Non-text content (images, files) cannot be restored safely; the copied text is left in place instead.
    }

    private static void SendCopyShortcut()
    {
        // Ctrl goes down first so that releasing a held Alt does not open the target app's menu.
        List<INPUT> inputs = [Key(VIRTUAL_KEY.VK_CONTROL, up: false)];
        foreach (VIRTUAL_KEY modifier in ModifiersToRelease)
        {
            if ((PInvoke.GetAsyncKeyState((int)modifier) & KeyDownBit) != 0)
            {
                inputs.Add(Key(modifier, up: true));
            }
        }

        inputs.Add(Key(VIRTUAL_KEY.VK_C, up: false));
        inputs.Add(Key(VIRTUAL_KEY.VK_C, up: true));
        inputs.Add(Key(VIRTUAL_KEY.VK_CONTROL, up: true));
        PInvoke.SendInput(inputs.ToArray(), System.Runtime.CompilerServices.Unsafe.SizeOf<INPUT>());
    }

    private static INPUT Key(VIRTUAL_KEY key, bool up) => new()
    {
        type = INPUT_TYPE.INPUT_KEYBOARD,
        Anonymous = new INPUT._Anonymous_e__Union
        {
            ki = new KEYBDINPUT { wVk = key, dwFlags = up ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0 },
        },
    };
}