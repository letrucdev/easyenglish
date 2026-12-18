using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;
using EasyEnglish.Core.Capture;
using EasyEnglish.Core.Language;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using Windows.Graphics;

namespace EasyEnglish.App.Popup;

public sealed partial class PopupWindow : Window
{
    public const double WordWidth = 400;
    public const double SentenceWidth = 600;
    public const double ParagraphWidth = 560;
    private const double CursorOffset = 12;
    private const double MaxHeightShare = 0.85;
    private const double MinHeight = 120;
    private static readonly Thickness MessageMargin = new(12);

    private readonly IServiceProvider services;
    private readonly Stack<(UIElement View, double Width)> history = new();
    private readonly WindowFade fade;
    private PopupRequest? request;
    private double width = WordWidth;

    public PopupWindow(IServiceProvider services)
    {
        this.services = services;
        InitializeComponent();
        Title = Texts.AppDisplayName;
        WindowStyling.MakeFloating(this, takesFocus: true);
        services.GetRequiredService<ThemeService>().Track(this);
        fade = new WindowFade(this);
        Activated += OnActivated;
        AppWindow.Closing += (sender, args) =>
        {
            if (App.IsExiting)
            {
                return;
            }

            args.Cancel = true;
            ClosePopup();
        };
    }

    public bool IsPinned { get; set; }

    public bool IsOpen => AppWindow.IsVisible && !fade.IsHiding;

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
                Present(new ParagraphPopupView(paragraph, this), ParagraphWidth, newSelection: true);
                paragraph.Load(popupRequest, selection.Sentences);
                break;
            case SelectionKind.Sentence:
                SentencePopupViewModel sentence = services.GetRequiredService<SentencePopupViewModel>();
                Present(new SentencePopupView(sentence, this, canGoBack: false), SentenceWidth, newSelection: true);
                await sentence.LoadAsync(popupRequest);
                break;
            default:
                WordPopupViewModel word = services.GetRequiredService<WordPopupViewModel>();
                Present(new WordPopupView(word, this), WordWidth, newSelection: true);
                await word.LoadAsync(popupRequest);
                break;
        }
    }

    public void ShowMessage(string message, ScreenPoint point)
    {
        request = new PopupRequest(string.Empty, null, point, null, PrivateSource: false, AutoSave: false);
        IsPinned = false;
        history.Clear();
        InfoBar notice = new() { Severity = InfoBarSeverity.Warning, IsOpen = true, IsClosable = false, Message = message, Margin = MessageMargin };
        Present(notice, WordWidth, newSelection: true);
    }

    public void ClosePopup()
    {
        history.Clear();
        fade.Hide(() =>
        {
            AppWindow.Hide();
            Host.Content = null;
        });
    }

    public void OpenSentence(string sentence)
    {
        if (request is null || Host.Content is not UIElement current)
        {
            return;
        }

        history.Push((current, width));
        SentencePopupViewModel viewModel = services.GetRequiredService<SentencePopupViewModel>();
        Present(new SentencePopupView(viewModel, this, canGoBack: true), SentenceWidth, newSelection: false);
        viewModel.LoadAsync(request with { Text = sentence, Context = null, AutoSave = false }).Forget();
    }

    public void GoBack()
    {
        if (history.TryPop(out (UIElement View, double Width) previous))
        {
            Present(previous.View, previous.Width, newSelection: false);
        }
    }

    public void RefreshSize() => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Resize);

    // True when point (physical screen pixels) falls on the popup while it is on screen and not fading out.
    public bool Contains(ScreenPoint point)
    {
        if (!IsOpen)
        {
            return false;
        }

        PointInt32 position = AppWindow.Position;
        SizeInt32 size = AppWindow.Size;
        return point.X >= position.X && point.X < position.X + size.Width
            && point.Y >= position.Y && point.Y < position.Y + size.Height;
    }

    // A new selection opens in a new place, so it fades in from transparent even when the popup is still open:
    // moving a visible window shows its old content at the new place for a frame (D69).
    private void Present(UIElement view, double viewWidth, bool newSelection)
    {
        fade.Show(
            () =>
            {
                width = viewWidth;
                Host.Content = view;
                Scroller.ChangeView(null, 0, null, disableAnimation: true);
                Resize();
                Activate();
            },
            restart: newSelection);
    }

    private void Resize()
    {
        if (request is null || Host.Content is not UIElement view)
        {
            return;
        }

        view.Measure(new Windows.Foundation.Size(width, double.PositiveInfinity));
        double maxHeight = WindowStyling.WorkAreaHeightDip(request.Point) * MaxHeightShare;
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