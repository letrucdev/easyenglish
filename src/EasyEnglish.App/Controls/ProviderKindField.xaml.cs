using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// One field of a provider row, the same in onboarding and Settings (D48).
public sealed partial class ProviderKindField : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(ProviderRowViewModel),
        typeof(ProviderKindField),
        new PropertyMetadata(null, (d, _) => ((ProviderKindField)d).Bindings.Update()));

    public ProviderKindField() => InitializeComponent();

    public ProviderRowViewModel? Row
    {
        get => (ProviderRowViewModel?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }
}