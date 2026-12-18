using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// The memory hook of an item with "Tạo mẹo nhớ mới (AI)", its styles and the proposal to keep or drop (D119, D120).
public sealed partial class MemoryHookPanel : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel), typeof(MemoryHookViewModel), typeof(MemoryHookPanel), new PropertyMetadata(null));

    public MemoryHookPanel() => InitializeComponent();

    public MemoryHookViewModel ViewModel
    {
        get => (MemoryHookViewModel)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    // The notebook shows the example sentences and says when there is no hook; the review answer stays short.
    public bool ShowExamples { get; set; }

    public bool ShowEmptyText { get; set; }

    public static Visibility ShowWhenEmpty(string hook, bool showEmptyText) =>
        showEmptyText && string.IsNullOrEmpty(hook) ? Visibility.Visible : Visibility.Collapsed;
}