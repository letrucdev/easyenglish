using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// A small ring with a caption, shown only while something is being looked up or asked (D47).
public sealed partial class BusyLine : UserControl
{
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive),
        typeof(bool),
        typeof(BusyLine),
        new PropertyMetadata(false, (d, e) => ((BusyLine)d).Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed));

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(BusyLine), new PropertyMetadata(string.Empty));

    public BusyLine() => InitializeComponent();

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}