using EasyEnglish.App.Controls;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Infrastructure;

// Asks a user who finished onboarding before D113, or before the terms changed, to agree to the current terms.
public static class TermsPrompt
{
    // True when the user agreed; closing the dialog any other way means the app exits.
    public static async Task<bool> AskAsync(XamlRoot root)
    {
        TermsAgreement agreement = new();
        StackPanel content = new() { Spacing = 16 };
        content.Children.Add(new TextBlock { Text = Texts.TermsDialogMessage, TextWrapping = TextWrapping.Wrap });
        content.Children.Add(agreement);

        // No default button: Enter must not agree for the user.
        ContentDialog dialog = Dialogs.Create(root, Texts.TermsDialogTitle, content, Texts.TermsAgreeButton, ContentDialogButton.None);
        dialog.CloseButtonText = Texts.ExitAppButton;
        dialog.IsPrimaryButtonEnabled = false;
        agreement.AcceptedChanged += (_, _) => dialog.IsPrimaryButtonEnabled = agreement.IsAccepted;
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}