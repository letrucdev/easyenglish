using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Popup;

public sealed partial class SentencePopupView : UserControl
{
    private readonly IPopupHost host;

    public SentencePopupView(SentencePopupViewModel viewModel, IPopupHost host, bool canGoBack)
    {
        ViewModel = viewModel;
        this.host = host;
        CanGoBack = canGoBack;
        InitializeComponent();
        ViewModel.ContentChanged += (_, _) => host.RefreshSize();

        // The pin belongs to the window: a view shown again (back, or a sentence opened) shows its current state.
        Loaded += (_, _) => PinButton.IsChecked = host.IsPinned;
    }

    public SentencePopupViewModel ViewModel { get; }

    public bool CanGoBack { get; }

    private void OnBackClick(object sender, RoutedEventArgs e) => host.GoBack();

    private void OnPinClick(object sender, RoutedEventArgs e) => host.IsPinned = PinButton.IsChecked == true;

    private void OnCopyClick(object sender, RoutedEventArgs e) => WordPopupView.CopyText(ViewModel.ClipboardText);

    private void OnCloseClick(object sender, RoutedEventArgs e) => host.ClosePopup();
}