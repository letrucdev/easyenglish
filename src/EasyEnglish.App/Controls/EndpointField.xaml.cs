using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// One field of a provider row, the same in onboarding and Settings (D48).
public sealed partial class EndpointField : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(ProviderRowViewModel),
        typeof(EndpointField),
        new PropertyMetadata(null, (d, _) => ((EndpointField)d).Bindings.Update()));

    public EndpointField() => InitializeComponent();

    public ProviderRowViewModel? Row
    {
        get => (ProviderRowViewModel?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }
}