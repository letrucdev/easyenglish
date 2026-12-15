using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Popup;

public sealed partial class ParagraphPopupView : UserControl
{
    private readonly IPopupHost host;

    public ParagraphPopupView(ParagraphPopupViewModel viewModel, IPopupHost host)
    {
        ViewModel = viewModel;
        this.host = host;
        InitializeComponent();
        ViewModel.ContentChanged += (_, _) => host.RefreshSize();
    }

    public ParagraphPopupViewModel ViewModel { get; }

    private void OnSentenceClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is string sentence)
        {
            host.OpenSentence(sentence);
        }
    }

    private void OnPinClick(object sender, RoutedEventArgs e) => host.IsPinned = PinButton.IsChecked == true;

    private void OnCopyClick(object sender, RoutedEventArgs e) => WordPopupView.CopyText(ViewModel.ClipboardText);

    private void OnCloseClick(object sender, RoutedEventArgs e) => host.ClosePopup();
}