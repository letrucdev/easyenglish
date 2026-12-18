using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

public sealed partial class AddAppButton : UserControl
{
    public static readonly DependencyProperty AccessibleNameProperty = DependencyProperty.Register(
        nameof(AccessibleName), typeof(string), typeof(AddAppButton), new PropertyMetadata(string.Empty));

    public AddAppButton() => InitializeComponent();

    public event RoutedEventHandler? FromRunningRequested;

    public event RoutedEventHandler? FromExeRequested;

    // Which list the button adds to, for screen readers; the visible text is the same for both lists.
    public string AccessibleName
    {
        get => (string)GetValue(AccessibleNameProperty);
        set => SetValue(AccessibleNameProperty, value);
    }

    private void OnFromRunningClick(object sender, RoutedEventArgs e) => FromRunningRequested?.Invoke(this, e);

    private void OnFromExeClick(object sender, RoutedEventArgs e) => FromExeRequested?.Invoke(this, e);
}