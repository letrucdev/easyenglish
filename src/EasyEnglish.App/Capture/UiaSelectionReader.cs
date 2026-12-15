using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using Windows.Win32.UI.Accessibility;

namespace EasyEnglish.App.Capture;

// Reads the current text selection through UI Automation on a thread-pool (MTA) thread, one call at a time.
public sealed partial class UiaSelectionReader(ILogger<UiaSelectionReader> logger) : IDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(300);

    // Focus often sits on a child of the element that exposes TextPattern (for example in web pages).
    private const int MaxAncestorsToCheck = 5;
    private const int WholeRange = -1;

    private readonly SemaphoreSlim oneAtATime = new(1, 1);
    private IUIAutomation? automation;

    public void Dispose() => oneAtATime.Dispose();

    public async Task<string?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!await oneAtATime.WaitAsync(0, cancellationToken))
        {
            return null;
        }

        Task<string?> read = Task.Run(ReadSelection, cancellationToken);
        try
        {
            Task finished = await Task.WhenAny(read, Task.Delay(Timeout, cancellationToken));
            return finished == read ? await read : null;
        }
        finally
        {
            // A slow target app may keep the UIA call running; release the gate only when it really ends.
            _ = read.ContinueWith(_ => oneAtATime.Release(), TaskScheduler.Default);
        }
    }

    private string? ReadSelection()
    {
        try
        {
            automation ??= (IUIAutomation)new CUIAutomation8();
            IUIAutomationElement? element = automation.GetFocusedElement();
            IUIAutomationTreeWalker walker = automation.ControlViewWalker;
            for (int depth = 0; element is not null && depth <= MaxAncestorsToCheck; depth++)
            {
                if (element.CurrentIsPassword)
                {
                    return null;
                }

                if (element.GetCurrentPattern(UIA_PATTERN_ID.UIA_TextPatternId) is IUIAutomationTextPattern pattern)
                {
                    string text = SelectedText(pattern);
                    return string.IsNullOrWhiteSpace(text) ? null : text;
                }

                element = walker.GetParentElement(element);
            }
        }
        catch (COMException exception)
        {
            LogReadFailed(exception.HResult);
        }

        return null;
    }

    private static unsafe string SelectedText(IUIAutomationTextPattern pattern)
    {
        IUIAutomationTextRangeArray ranges = pattern.GetSelection();
        List<string> parts = [];
        for (int i = 0; i < ranges.Length; i++)
        {
            Windows.Win32.Foundation.BSTR text = ranges.GetElement(i).GetText(WholeRange);
            try
            {
                parts.Add(text.ToString() ?? string.Empty);
            }
            finally
            {
                Marshal.FreeBSTR((nint)text.Value);
            }
        }

        return string.Join(' ', parts);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "UI Automation could not read the selection (HRESULT {HResult}).")]
    private partial void LogReadFailed(int hResult);
}