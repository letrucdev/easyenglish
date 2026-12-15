using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;
using EasyEnglish.Core.Language;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace EasyEnglish.App.Popup;

public sealed partial class PopupWindow : Window, IPopupHost
{
    public const double WordWidth = 400;
    public const double SentenceWidth = 600;
    public const double ParagraphWidth = 560;
    private const double CursorOffset = 12;
    private const double MaxHeightShare = 0.85;
    private const double MinHeight = 120;

    private readonly IServiceProvider services;
    private readonly Stack<(UIElement View, double Width)> history = new();
    private PopupRequest? request;
    private double width = WordWidth;

    public PopupWindow(IServiceProvider services)
    {
        this.services = services;
        InitializeComponent();
        WindowStyling.MakeFloating(this, takesFocus: true);
        Activated += OnActivated;
        AppWindow.Closing += (sender, args) =>
        {
            args.Cancel = true;
            ClosePopup();
        };
    }

    public bool IsPinned { get; set; }

    public async Task ShowAsync(PopupRequest popupRequest, ClassifiedSelection selection)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        ArgumentNullException.ThrowIfNull(selection);
        request = popupRequest;
        IsPinned = false;
        history.Clear();

        switch (selection.Kind)
        {
            case SelectionKind.Paragraph:
                ParagraphPopupViewModel paragraph = services.GetRequiredService<ParagraphPopupViewModel>();
                Present(new ParagraphPopupView(paragraph, this), ParagraphWidth);
                await paragraph.LoadAsync(popupRequest, selection.Sentences);
                break;
            case SelectionKind.Sentence:
                SentencePopupViewModel sentence = services.GetRequiredService<SentencePopupViewModel>();
                Present(new SentencePopupView(sentence, this, canGoBack: false), SentenceWidth);
                await sentence.LoadAsync(popupRequest);
                break;
            default:
                WordPopupViewModel word = services.GetRequiredService<WordPopupViewModel>();
                Present(new WordPopupView(word, this), WordWidth);
                await word.LoadAsync(popupRequest);
                break;
        }
    }

    public void ShowMessage(string message, Core.Capture.ScreenPoint point)
    {
        request = new PopupRequest(string.Empty, null, point, null, PrivateSource: false, AutoSave: false);
        IsPinned = false;
        history.Clear();
        InfoBar notice = new() { Severity = InfoBarSeverity.Warning, IsOpen = true, IsClosable = false, Message = message, Margin = new Thickness(12) };
        Present(notice, WordWidth);
    }

    public void ClosePopup()
    {
        history.Clear();
        Host.Content = null;
        AppWindow.Hide();
    }

    public void OpenSentence(string sentence)
    {
        if (request is null || Host.Content is not UIElement current)
        {
            return;
        }

        history.Push((current, width));
        SentencePopupViewModel viewModel = services.GetRequiredService<SentencePopupViewModel>();
        Present(new SentencePopupView(viewModel, this, canGoBack: true), SentenceWidth);
        _ = viewModel.LoadAsync(request with { Text = sentence, Context = null, AutoSave = false });
    }

    public void GoBack()
    {
        if (history.TryPop(out (UIElement View, double Width) previous))
        {
            Present(previous.View, previous.Width);
        }
    }

    public void RefreshSize() => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Resize);

    private void Present(UIElement view, double viewWidth)
    {
        width = viewWidth;
        Host.Content = view;
        Scroller.ChangeView(null, 0, null, disableAnimation: true);
        Resize();
        Activate();
    }

    private void Resize()
    {
        if (request is null || Host.Content is not UIElement view)
        {
            return;
        }

        view.Measure(new Windows.Foundation.Size(width, double.PositiveInfinity));
        double maxHeight = WindowStyling.WorkAreaHeightDip(this, request.Point) * MaxHeightShare;
        double height = Math.Clamp(view.DesiredSize.Height, MinHeight, maxHeight);
        WindowStyling.PlaceNear(this, request.Point, width, height, CursorOffset);
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated && !IsPinned)
        {
            ClosePopup();
        }
    }

    private void OnEscape(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        ClosePopup();
    }
}