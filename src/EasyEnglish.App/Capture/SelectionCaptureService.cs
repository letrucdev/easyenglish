using EasyEnglish.App.Settings;
using EasyEnglish.Core.Capture;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;

namespace EasyEnglish.App.Capture;

public enum CaptureOrigin
{
    Gesture,
    Hotkey,
}

// Text is null when UI Automation could not read the selection; the clipboard fallback can still run on demand, but
// only while Window is still in front.
public sealed record CapturedSelection(CaptureOrigin Origin, string? Text, string? Paragraph, ScreenPoint Point, string? ProcessName, nint Window);

public sealed partial class SelectionCaptureService(
    NativeInputThread input,
    UiaSelectionReader uia,
    SettingsStore settings,
    ILogger<SelectionCaptureService> logger) : IDisposable
{
    // Time for the target app to update its selection after the button is released; longer after a click so a
    // third click (line selection) can still follow.
    private static readonly TimeSpan DragSettle = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan MultiClickSettle = TimeSpan.FromMilliseconds(220);

    private readonly CancellationTokenSource stopping = new();
    private DispatcherQueue? dispatcher;
    private CancellationTokenSource? pending;
    private DateTimeOffset? pausedUntil;

    public event EventHandler<CapturedSelection>? SelectionCaptured;

    public event EventHandler<ScreenPoint>? PointerPressed;

    public bool IsPaused => pausedUntil is { } until && until > DateTimeOffset.Now;

    public bool HotkeyAvailable => input.HotkeyRegistered;

    public async Task StartAsync(DispatcherQueue uiDispatcher)
    {
        dispatcher = uiDispatcher;
        await input.StartAsync();
        _ = Task.Run(() => ReadEventsAsync(stopping.Token));
    }

    public void Pause(TimeSpan? duration) => pausedUntil = duration is { } d ? DateTimeOffset.Now + d : DateTimeOffset.MaxValue;

    public void Resume() => pausedUntil = null;

    public void Dispose()
    {
        stopping.Cancel();
        pending?.Cancel();
        input.Dispose();
        stopping.Dispose();
        pending?.Dispose();
    }

    private async Task ReadEventsAsync(CancellationToken cancellationToken)
    {
        await foreach (NativeInput item in input.Events.ReadAllAsync(cancellationToken))
        {
            try
            {
                await HandleAsync(item, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // A newer gesture replaced this one.
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One failed capture must not stop the loop that serves every later selection.
                LogCaptureFailed(exception);
            }
        }
    }

    private async Task HandleAsync(NativeInput item, CancellationToken cancellationToken)
    {
        switch (item.Kind)
        {
            case NativeInputKind.MouseDown:
                Post(() => PointerPressed?.Invoke(this, item.Point));
                break;
            case NativeInputKind.Gesture when !IsPaused && settings.Current.Trigger != TriggerMode.HotkeyOnly:
                await CaptureAsync(CaptureOrigin.Gesture, item, item.Gesture == SelectionGesture.MultiClick ? MultiClickSettle : DragSettle, cancellationToken);
                break;
            case NativeInputKind.Hotkey when !IsPaused:
                await CaptureAsync(CaptureOrigin.Hotkey, item, TimeSpan.Zero, cancellationToken);
                break;
        }
    }

    private async Task CaptureAsync(CaptureOrigin origin, NativeInput item, TimeSpan settle, CancellationToken cancellationToken)
    {
        pending?.Cancel();
        pending?.Dispose();
        pending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken token = pending.Token;

        await Task.Delay(settle, token);
        nint window = ForegroundApp.Window();
        string? process = ForegroundApp.ProcessName(window);
        if (process is not null && ProcessRules.IsExcluded(process, settings.Current.ExcludedApps))
        {
            return;
        }

        UiaReadResult read = await uia.ReadAsync(token);
        token.ThrowIfCancellationRequested();
        if (read.InPasswordField)
        {
            return;
        }

        CapturedSelection selection = new(origin, read.Selection?.Text, read.Selection?.Paragraph, item.Point, process, window);
        Post(() => SelectionCaptured?.Invoke(this, selection));
    }

    private void Post(Action action) => dispatcher?.TryEnqueue(() => action());

    [LoggerMessage(Level = LogLevel.Warning, Message = "Capturing a selection failed.")]
    private partial void LogCaptureFailed(Exception exception);
}