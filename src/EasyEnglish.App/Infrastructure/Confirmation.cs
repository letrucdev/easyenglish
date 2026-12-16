using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Infrastructure;

// Every delete or remove action asks first (decision D50). Cancel is the default button, so Enter never deletes.
public static class Confirmation
{
    public static async Task<bool> AskAsync(XamlRoot root, string title, string message, string confirmText)
    {
        ArgumentNullException.ThrowIfNull(root);
        ContentDialog dialog = new()
        {
            XamlRoot = root,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = confirmText,
            CloseButtonText = Texts.Get("CancelButtonText"),
            DefaultButton = ContentDialogButton.Close,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}