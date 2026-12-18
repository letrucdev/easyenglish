using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Popup;

public sealed partial class WordPopupView : UserControl
{
    public WordPopupView(WordPopupViewModel viewModel, PopupWindow host)
    {
        ViewModel = viewModel;
        InitializeComponent();
        WindowButtons.Attach(host, () => ViewModel.ClipboardText);
        ViewModel.ContentChanged += (_, _) => host.RefreshSize();
    }

    public WordPopupViewModel ViewModel { get; }
}