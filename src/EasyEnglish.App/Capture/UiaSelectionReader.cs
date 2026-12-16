using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using Windows.Win32.UI.Accessibility;

namespace EasyEnglish.App.Capture;

// Paragraph is the text around the selection, used to find the sentence a word was selected in.
public sealed record SelectionRead(string Text, string? Paragraph);

// InPasswordField: the focus is in a password box, which is never read, not even through the clipboard (D14).
public readonly record struct UiaReadResult(SelectionRead? Selection, bool InPasswordField)
{
    public static UiaReadResult Unreadable => default;

    public static UiaReadResult PasswordField => new(null, InPasswordField: true);
}

// Reads the current text selection through UI Automation on a thread-pool (MTA) thread, one call at a time.
public sealed partial class UiaSelectionReader(ILogger<UiaSelectionReader> logger) : IDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(300);

    // Focus often sits on a child of the element that exposes TextPattern (for example in web pages).
    private const int MaxAncestorsToCheck = 5;
    private const int WholeRange = -1;
    private const int MaxParagraphLength = 2000;

    private readonly SemaphoreSlim oneAtATime = new(1, 1);
    private IUIAutomation? automation;

    public void Dispose() => oneAtATime.Dispose();

    public async Task<UiaReadResult> ReadAsync(CancellationToken cancellationToken)
    {
        if (!await oneAtATime.WaitAsync(0, cancellationToken))
        {
            return UiaReadResult.Unreadable;
        }

        Task<UiaReadResult> read = Task.Run(ReadSelection, cancellationToken);
        try
        {
            Task finished = await Task.WhenAny(read, Task.Delay(Timeout, cancellationToken));
            return finished == read ? await read : UiaReadResult.Unreadable;
        }
        finally
        {
            // A slow target app may keep the UIA call running; release the gate only when it really ends.
            _ = read.ContinueWith(_ => oneAtATime.Release(), TaskScheduler.Default);
        }
    }

    private UiaReadResult ReadSelection()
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
                    return UiaReadResult.PasswordField;
                }

                if (element.GetCurrentPattern(UIA_PATTERN_ID.UIA_TextPatternId) is IUIAutomationTextPattern pattern)
                {
                    return new UiaReadResult(Read(pattern), InPasswordField: false);
                }

                element = walker.GetParentElement(element);
            }
        }
        catch (COMException exception)
        {
            LogReadFailed(exception.HResult);
        }

        return UiaReadResult.Unreadable;
    }

    private static SelectionRead? Read(IUIAutomationTextPattern pattern)
    {
        IUIAutomationTextRangeArray ranges = pattern.GetSelection();
        if (ranges.Length == 0)
        {
            return null;
        }

        List<string> parts = [];
        for (int i = 0; i < ranges.Length; i++)
        {
            parts.Add(TakeString(ranges.GetElement(i).GetText(WholeRange)));
        }

        string text = string.Join(' ', parts);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        IUIAutomationTextRange paragraph = ranges.GetElement(0).Clone();
        paragraph.ExpandToEnclosingUnit(TextUnit.TextUnit_Paragraph);
        return new SelectionRead(text, TakeString(paragraph.GetText(MaxParagraphLength)));
    }

    private static unsafe string TakeString(Windows.Win32.Foundation.BSTR value)
    {
        try
        {
            return value.ToString() ?? string.Empty;
        }
        finally
        {
            Marshal.FreeBSTR((nint)value.Value);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "UI Automation could not read the selection (HRESULT {HResult}).")]
    private partial void LogReadFailed(int hResult);
}