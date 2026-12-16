using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;
using EasyEnglish.Core.Review;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

using Windows.System;

namespace EasyEnglish.App.Pages;

public sealed partial class ReviewPage : Page
{
    public ReviewPage()
    {
        ViewModel = App.Services.GetRequiredService<ReviewViewModel>();
        InitializeComponent();
        Responsive.Track(this, LayoutRoot);
        ViewModel.QuestionShown += OnQuestionShown;
        ViewModel.AnswerRevealed += OnAnswerRevealed;
    }

    public ReviewViewModel ViewModel { get; }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await ViewModel.StartAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.QuestionShown -= OnQuestionShown;
        ViewModel.AnswerRevealed -= OnAnswerRevealed;
    }

    private void OnQuestionShown(object? sender, EventArgs e)
    {
        Scroller.ChangeView(null, 0, null, disableAnimation: true);
        DiffText.Inlines.Clear();
        // Focus where the next keystroke belongs: the answer box, or the button that shows the answer.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (ViewModel.NeedsTypedAnswer)
            {
                AnswerBox.Focus(FocusState.Programmatic);
            }
            else
            {
                RevealButton.Focus(FocusState.Programmatic);
            }
        });
    }

    // Typed answers: matching letters plain, letters to add in green and underlined, letters to remove struck through in red.
    private void OnAnswerRevealed(object? sender, EventArgs e)
    {
        DiffText.Inlines.Clear();
        foreach (DiffSegment segment in ViewModel.DiffSegments)
        {
            Run run = new() { Text = segment.Text };
            switch (segment.Kind)
            {
                case DiffKind.Missing:
                    run.Foreground = (Brush)Application.Current.Resources["SystemFillColorSuccessBrush"];
                    run.TextDecorations = Windows.UI.Text.TextDecorations.Underline;
                    run.FontWeight = FontWeights.SemiBold;
                    break;
                case DiffKind.Extra:
                    run.Foreground = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"];
                    run.TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough;
                    break;
                default:
                    break;
            }

            DiffText.Inlines.Add(run);
        }

        DispatcherQueue.TryEnqueue(() => GoodButton.Focus(FocusState.Programmatic));
    }

    private void OnAnswerKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && !ViewModel.IsRevealed)
        {
            ViewModel.Reveal();
            e.Handled = true;
        }
    }

    // Shortcuts: Space or Enter shows the answer; 1-4 rate it once it is shown.
    private async void OnPageKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (!ViewModel.IsQuestion || e.OriginalSource is TextBox { IsReadOnly: false })
        {
            return;
        }

        if (!ViewModel.IsRevealed && e.Key is VirtualKey.Space or VirtualKey.Enter && !ViewModel.NeedsTypedAnswer)
        {
            ViewModel.Reveal();
            e.Handled = true;
            return;
        }

        ReviewRating? rating = e.Key switch
        {
            VirtualKey.Number1 or VirtualKey.NumberPad1 => ReviewRating.Again,
            VirtualKey.Number2 or VirtualKey.NumberPad2 => ReviewRating.Hard,
            VirtualKey.Number3 or VirtualKey.NumberPad3 => ReviewRating.Good,
            VirtualKey.Number4 or VirtualKey.NumberPad4 => ReviewRating.Easy,
            _ => null,
        };
        if (ViewModel.IsRevealed && rating is ReviewRating chosen)
        {
            e.Handled = true;
            await ViewModel.RateAsync(chosen);
        }
    }

    private async void OnRateClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is string tag && Enum.TryParse(tag, out ReviewRating rating))
        {
            await ViewModel.RateAsync(rating);
        }
    }

    private void OnOpenNotebookClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(NotebookPage));

    private void OnBackHomeClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(HomePage));
}