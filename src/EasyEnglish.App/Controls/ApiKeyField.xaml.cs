using EasyEnglish.App.Infrastructure;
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

    private async void OnRemoveKeyClick(object sender, RoutedEventArgs e)
    {
        if (Row is not null && await Confirmation.AskAsync(XamlRoot, Texts.Get("RemoveKeyTitle"), Texts.Get("RemoveKeyQuestion"), Texts.Get("RemoveConfirm")))
        {
            Row.RemoveKeyCommand.Execute(null);
        }
    }
}