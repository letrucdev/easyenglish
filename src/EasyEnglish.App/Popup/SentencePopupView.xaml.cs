using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Popup;

public sealed partial class SentencePopupView : UserControl
{
    private readonly PopupWindow host;

    public SentencePopupView(SentencePopupViewModel viewModel, PopupWindow host, bool canGoBack)
    {
        ViewModel = viewModel;
        this.host = host;
        CanGoBack = canGoBack;
        InitializeComponent();
        WindowButtons.Attach(host, () => ViewModel.ClipboardText);
        ViewModel.ContentChanged += (_, _) => host.RefreshSize();
    }

    public SentencePopupViewModel ViewModel { get; }

    public bool CanGoBack { get; }

    private void OnBackClick(object sender, RoutedEventArgs e) => host.GoBack();
}