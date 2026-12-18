using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// The terms summary and the "I agree" box, the same in the welcome step and in the dialog for existing users (D113).
public sealed partial class TermsAgreement : UserControl
{
    public static readonly DependencyProperty IsAcceptedProperty = DependencyProperty.Register(
        nameof(IsAccepted),
        typeof(bool),
        typeof(TermsAgreement),
        new PropertyMetadata(false, (d, _) => ((TermsAgreement)d).AcceptedChanged?.Invoke(d, EventArgs.Empty)));

    public TermsAgreement() => InitializeComponent();

    public event EventHandler? AcceptedChanged;

    public bool IsAccepted
    {
        get => (bool)GetValue(IsAcceptedProperty);
        set => SetValue(IsAcceptedProperty, value);
    }
}