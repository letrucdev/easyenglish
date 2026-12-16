using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// Provider, model, API key and endpoint fields of one AI provider, shared by Settings and onboarding.
public sealed partial class ProviderEditor : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(ProviderRowViewModel),
        typeof(ProviderEditor),
        new PropertyMetadata(null, (d, _) => ((ProviderEditor)d).Bindings.Update()));

    public ProviderEditor() => InitializeComponent();

    public ProviderRowViewModel? Row
    {
        get => (ProviderRowViewModel?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }
}