using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Popup;

public sealed partial class ParagraphPopupView : UserControl
{
    private readonly PopupWindow host;

    public ParagraphPopupView(ParagraphPopupViewModel viewModel, PopupWindow host)
    {
        ViewModel = viewModel;
        this.host = host;
        InitializeComponent();
        WindowButtons.Attach(host, () => ViewModel.ClipboardText);
        ViewModel.ContentChanged += (_, _) => host.RefreshSize();
    }

    public ParagraphPopupViewModel ViewModel { get; }

    private void OnSentenceClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is string sentence)
        {
            host.OpenSentence(sentence);
        }
    }
}