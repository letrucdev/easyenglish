using EasyEnglish.App.Infrastructure;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Popup;

// Pin, copy and close, the same in every popup view. The pin belongs to the window, so a view shown again (back, or
// a sentence opened from a paragraph) shows the window's current state.
public sealed partial class PopupWindowButtons : UserControl
{
    private PopupWindow? host;
    private Func<string>? textToCopy;

    public PopupWindowButtons()
    {
        InitializeComponent();
        Loaded += (_, _) => PinButton.IsChecked = host?.IsPinned == true;
    }

    public void Attach(PopupWindow popupHost, Func<string> clipboardText)
    {
        host = popupHost;
        textToCopy = clipboardText;
    }

    private void OnPinClick(object sender, RoutedEventArgs e)
    {
        if (host is not null)
        {
            host.IsPinned = PinButton.IsChecked == true;
        }
    }

    private void OnCopyClick(object sender, RoutedEventArgs e) => ClipboardText.Copy(textToCopy?.Invoke() ?? string.Empty);

    private void OnCloseClick(object sender, RoutedEventArgs e) => host?.ClosePopup();
}