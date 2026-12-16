using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.ApplicationModel.DataTransfer;

namespace EasyEnglish.App.Popup;

public sealed partial class WordPopupView : UserControl
{
    private readonly IPopupHost host;

    public WordPopupView(WordPopupViewModel viewModel, IPopupHost host)
    {
        ViewModel = viewModel;
        this.host = host;
        InitializeComponent();
        ViewModel.ContentChanged += (_, _) => host.RefreshSize();

        // The pin belongs to the window: a view shown again (back, or a sentence opened) shows its current state.
        Loaded += (_, _) => PinButton.IsChecked = host.IsPinned;
    }

    public WordPopupViewModel ViewModel { get; }

    private void OnPinClick(object sender, RoutedEventArgs e) => host.IsPinned = PinButton.IsChecked == true;

    private void OnCopyClick(object sender, RoutedEventArgs e) => CopyText(ViewModel.ClipboardText);

    private void OnCloseClick(object sender, RoutedEventArgs e) => host.ClosePopup();

    internal static void CopyText(string text)
    {
        DataPackage package = new();
        package.SetText(text);
        Clipboard.SetContent(package);
    }
}