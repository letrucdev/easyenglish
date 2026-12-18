using EasyEnglish.App.Capture;
using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.App.ViewModels;
using EasyEnglish.Core.Capture;
using EasyEnglish.Core.Language;

namespace EasyEnglish.App.Popup;

// Turns captured selections into the floating button or the translation popup, following the trigger mode (D6).
public sealed class PopupCoordinator(
    SelectionCaptureService capture,
    SettingsStore settings,
    SpeechService speech,
    ClipboardSelectionReader clipboard,
    IServiceProvider services)
{
    private SelectionButtonWindow? button;
    private PopupWindow? popup;
    private CapturedSelection? lastSelection;

    public void Start()
    {
        button = new SelectionButtonWindow();
        button.ActionInvoked += OnButtonAction;
        popup = new PopupWindow(services);
        capture.SelectionCaptured += OnSelectionCaptured;
        capture.PointerPressed += OnPointerPressed;
    }

    // On exit: windows that were created but never shown keep the XAML message loop alive after Application.Exit.
    public void CloseWindows()
    {
        capture.SelectionCaptured -= OnSelectionCaptured;
        capture.PointerPressed -= OnPointerPressed;
        button?.Close();
        popup?.Close();
    }

    private void OnPointerPressed(object? sender, ScreenPoint point)
    {
        if (button is { IsShown: true } && !button.Contains(point))
        {
            button.HideToolbar();
        }

        // A popup opened by a selection in another app does not get focus (Windows keeps it with that app), so it never
        // hears that the user clicked away; the mouse hook closes it instead, before the next selection starts.
        if (popup is { IsOpen: true, IsPinned: false } && !popup.Contains(point) && button?.Contains(point) != true)
        {
            popup.ClosePopup();
        }
    }

    private void OnSelectionCaptured(object? sender, CapturedSelection selection)
    {
        lastSelection = selection;
        if (selection.Origin == CaptureOrigin.Hotkey)
        {
            OpenAsync(selection, autoSave: false).Forget();
            return;
        }

        switch (settings.Current.Trigger)
        {
            case TriggerMode.ButtonFirst when selection.Text is null || SelectionClassifier.Classify(selection.Text).Kind != SelectionKind.Empty:
                button?.ShowAt(selection.Point);
                break;
            case TriggerMode.AutoPopup when selection.Text is not null:
                OpenAsync(selection, autoSave: false).Forget();
                break;
        }
    }

    private void OnButtonAction(object? sender, SelectionAction action)
    {
        if (lastSelection is not CapturedSelection selection)
        {
            return;
        }

        Task work = action switch
        {
            SelectionAction.Translate => OpenAsync(selection, autoSave: false),
            SelectionAction.QuickSave => OpenAsync(selection, autoSave: true),
            SelectionAction.Speak => SpeakAsync(selection),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
        };
        work.Forget();
    }

    private async Task OpenAsync(CapturedSelection selection, bool autoSave)
    {
        if (popup is null)
        {
            return;
        }

        string? text = await ReadTextAsync(selection);
        button?.HideToolbar();
        ClassifiedSelection classified = SelectionClassifier.Classify(text);
        if (classified.Kind == SelectionKind.Empty)
        {
            popup.ShowMessage(Texts.SelectionUnreadable, selection.Point);
            return;
        }

        string? context = classified.Kind is SelectionKind.Word or SelectionKind.Phrase
            ? ContextFinder.SentenceContaining(selection.Paragraph, classified.Text)
            : null;
        bool privateSource = ProcessRules.IsPrivate(selection.ProcessName, settings.Current.PrivateApps);
        PopupRequest request = new(classified.Text, context, selection.Point, selection.ProcessName, privateSource, autoSave);
        await popup.ShowAsync(request, classified);
    }

    // Reading through the clipboard can take a second, so the toolbar shows a busy ring meanwhile.
    private async Task<string?> ReadTextAsync(CapturedSelection selection)
    {
        if (selection.Text is not null)
        {
            return selection.Text;
        }

        button?.ShowBusy(selection.Point);
        return await clipboard.CopySelectionAsync(selection, settings.Current, CancellationToken.None);
    }

    private async Task SpeakAsync(CapturedSelection selection)
    {
        string? text = await ReadTextAsync(selection);
        if (selection.Text is null)
        {
            button?.ShowAt(selection.Point);
        }

        if (text is not null)
        {
            await speech.SpeakAsync(text, settings.Current.DefaultAccent);
        }
    }
}