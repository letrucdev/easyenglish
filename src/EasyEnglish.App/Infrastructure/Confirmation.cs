using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Infrastructure;

// Every delete or remove action asks first (decision D50). Cancel is the default button, so Enter never deletes.
public static class Confirmation
{
    public static async Task<bool> AskAsync(XamlRoot root, string title, string message, string confirmText)
    {
        ContentDialog dialog = Dialogs.Create(root, title, new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, confirmText, ContentDialogButton.Close);
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}

public static class Dialogs
{
    // A Fluent content dialog with the app's Cancel button.
    public static ContentDialog Create(XamlRoot root, string title, object content, string primaryText, ContentDialogButton defaultButton)
    {
        ArgumentNullException.ThrowIfNull(root);
        return new ContentDialog
        {
            XamlRoot = root,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
            Title = title,
            Content = content,
            PrimaryButtonText = primaryText,
            CloseButtonText = Texts.CancelButtonText,
            DefaultButton = defaultButton,
            // A dialog does not inherit the window root's theme by itself (D99).
            RequestedTheme = (root.Content as FrameworkElement)?.ActualTheme ?? ElementTheme.Default,
        };
    }
}