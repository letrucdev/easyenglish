using System.Runtime.InteropServices;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Capture;

using Microsoft.Extensions.Logging;

using Windows.ApplicationModel.DataTransfer;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace EasyEnglish.App.Capture;

// Fallback for apps without UI Automation text support: copy with Ctrl+C, read, then put the previous text back.
// Used only after the user asks for a translation, never in terminals or private apps (phase 1 assessment, D87).
public sealed partial class ClipboardSelectionReader(ILogger<ClipboardSelectionReader> logger)
{
    public static readonly TimeSpan Wait = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan SlowAppWait = TimeSpan.FromMilliseconds(1200);
    // A copy that arrives after the wait still replaces the user's clipboard, so it is watched for this long more.
    private static readonly TimeSpan LateCopyWait = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);

    private static readonly VIRTUAL_KEY[] ModifiersToRelease = [VIRTUAL_KEY.VK_MENU, VIRTUAL_KEY.VK_SHIFT, VIRTUAL_KEY.VK_LWIN, VIRTUAL_KEY.VK_RWIN];

    // Must run on the UI thread: the WinRT clipboard needs a thread with a dispatcher.
    public async Task<string?> CopySelectionAsync(CapturedSelection selection, AppSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(settings);
        if (!ProcessRules.MayUseClipboard(selection.ProcessName, settings.PrivateApps, settings.ExcludedApps)
            || !ForegroundApp.IsInFront(selection.Window))
        {
            return null;
        }

        string processName = selection.ProcessName!;
        DataPackageView before = Clipboard.GetContent();
        bool wasEmpty = before.AvailableFormats.Count == 0;
        string? previousText = before.Contains(StandardDataFormats.Text) ? await before.GetTextAsync() : null;

        uint sequence = PInvoke.GetClipboardSequenceNumber();
        if (!SendCopyShortcut())
        {
            return null;
        }

        try
        {
            TimeSpan wait = ProcessRules.Matches(ProcessRules.SlowClipboardApps, processName) ? SlowAppWait : Wait;
            if (!await WaitForChangeAsync(sequence, wait, cancellationToken))
            {
                return null;
            }

            DataPackageView after = Clipboard.GetContent();
            string? copied = after.Contains(StandardDataFormats.Text) ? await after.GetTextAsync() : null;
            return string.IsNullOrWhiteSpace(copied) ? null : copied;
        }
        finally
        {
            // Whatever happened after the shortcut, a clipboard we changed gets the user's text back, even a late copy.
            if (PInvoke.GetClipboardSequenceNumber() != sequence)
            {
                Restore(previousText, wasEmpty);
            }
            else
            {
                RestoreLateCopyAsync(sequence, ForegroundApp.ProcessId(selection.Window), previousText, wasEmpty).Forget();
            }
        }
    }

    // Only the target app's late copy is undone; a copy the user makes meanwhile (the natural reaction to a failed
    // capture) is left alone.
    private static async Task RestoreLateCopyAsync(uint sequence, uint targetProcessId, string? previousText, bool wasEmpty)
    {
        if (await WaitForChangeAsync(sequence, LateCopyWait, CancellationToken.None)
            && targetProcessId != 0
            && ForegroundApp.ProcessId(PInvoke.GetClipboardOwner()) == targetProcessId)
        {
            Restore(previousText, wasEmpty);
        }
    }

    private static async Task<bool> WaitForChangeAsync(uint sequence, TimeSpan wait, CancellationToken cancellationToken)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + wait;
        while (PInvoke.GetClipboardSequenceNumber() == sequence)
        {
            if (DateTimeOffset.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(PollInterval, cancellationToken);
        }

        return true;
    }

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

    // False when Windows took none of the key presses; a block by UIPI (an elevated target) is not reported at all.
    private bool SendCopyShortcut()
    {
        // Ctrl goes down first so that releasing a held Alt does not open the target app's menu.
        List<INPUT> inputs = [Key(VIRTUAL_KEY.VK_CONTROL, up: false)];
        foreach (VIRTUAL_KEY modifier in ModifiersToRelease)
        {
            if ((PInvoke.GetAsyncKeyState((int)modifier) & KeyboardState.KeyDownBit) != 0)
            {
                inputs.Add(Key(modifier, up: true));
            }
        }

        inputs.Add(Key(VIRTUAL_KEY.VK_C, up: false));
        inputs.Add(Key(VIRTUAL_KEY.VK_C, up: true));
        inputs.Add(Key(VIRTUAL_KEY.VK_CONTROL, up: true));
        uint sent = PInvoke.SendInput(inputs.ToArray(), System.Runtime.CompilerServices.Unsafe.SizeOf<INPUT>());
        if (sent != inputs.Count)
        {
            LogSendInputFailed(logger, Marshal.GetLastPInvokeError());
            return false;
        }

        return true;
    }

    private static INPUT Key(VIRTUAL_KEY key, bool up) => new()
    {
        type = INPUT_TYPE.INPUT_KEYBOARD,
        Anonymous = new INPUT._Anonymous_e__Union
        {
            ki = new KEYBDINPUT { wVk = key, dwFlags = up ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0 },
        },
    };

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ctrl+C could not be sent to the app (Win32 error {Error}).")]
    private static partial void LogSendInputFailed(ILogger logger, int error);
}