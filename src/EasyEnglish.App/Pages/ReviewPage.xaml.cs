using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

using Windows.System;

namespace EasyEnglish.App.Pages;

public sealed partial class ReviewPage : ResponsivePage
{
    public ReviewPage()
    {
        ViewModel = App.Services.GetRequiredService<ReviewViewModel>();
        InitializeComponent();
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

    // The difference itself is drawn by the page from ViewModel.DiffSegments with theme-aware styles.
    private void OnAnswerRevealed(object? sender, EventArgs e) =>
        DispatcherQueue.TryEnqueue(() => GoodButton.Focus(FocusState.Programmatic));

    private void OnAnswerKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && !ViewModel.IsRevealed)
        {
            ViewModel.Reveal();
            e.Handled = true;
        }
    }

    // Space or Enter shows the answer; 1-4 rate it through the rating buttons' keyboard accelerators. Space and Enter
    // stay here because they also press whichever button has focus.
    private void OnPageKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (ViewModel.IsQuestion && !ViewModel.IsRevealed && !ViewModel.NeedsTypedAnswer
            && e.OriginalSource is not TextBox { IsReadOnly: false } && e.Key is VirtualKey.Space or VirtualKey.Enter)
        {
            ViewModel.Reveal();
            e.Handled = true;
        }
    }

    private void OnOpenNotebookClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(NotebookPage));

    private void OnBackHomeClick(object sender, RoutedEventArgs e) => App.ShowMainWindow(typeof(HomePage));
}