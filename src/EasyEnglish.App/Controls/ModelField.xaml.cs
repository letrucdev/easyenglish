using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

public sealed partial class ModelField : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(ProviderRowViewModel),
        typeof(ModelField),
        new PropertyMetadata(null, (d, _) => ((ModelField)d).Bindings.Update()));

    public ModelField() => InitializeComponent();

    public ProviderRowViewModel? Row
    {
        get => (ProviderRowViewModel?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }
}