using System.Windows.Input;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// What a popup says about its AI request: why it failed, with a button to ask again, and the month's spending near
// its limit (D92). Each line is hidden while it has no text.
public sealed partial class AiNotices : UserControl
{
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message), typeof(string), typeof(AiNotices), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(
        nameof(RetryCommand), typeof(ICommand), typeof(AiNotices), new PropertyMetadata(null));

    public static readonly DependencyProperty LimitWarningProperty = DependencyProperty.Register(
        nameof(LimitWarning), typeof(string), typeof(AiNotices), new PropertyMetadata(string.Empty));

    public AiNotices() => InitializeComponent();

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    public string LimitWarning
    {
        get => (string)GetValue(LimitWarningProperty);
        set => SetValue(LimitWarningProperty, value);
    }
}