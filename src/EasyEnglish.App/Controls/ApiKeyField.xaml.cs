using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

public sealed partial class ApiKeyField : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(ProviderRowViewModel),
        typeof(ApiKeyField),
        new PropertyMetadata(null, (d, _) => ((ApiKeyField)d).Bindings.Update()));

    public ApiKeyField() => InitializeComponent();

    public ProviderRowViewModel? Row
    {
        get => (ProviderRowViewModel?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }

    // Deleting a saved key needs a second click in the flyout, so it never happens by accident.
    private void OnRemoveKeyConfirmed(object sender, RoutedEventArgs e)
    {
        RemoveKeyFlyout.Hide();
        Row?.RemoveKeyCommand.Execute(null);
    }
}