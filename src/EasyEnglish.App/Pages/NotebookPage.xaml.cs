using System.ComponentModel;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace EasyEnglish.App.Pages;

public sealed partial class NotebookPage : ResponsivePage
{
    // Below this page width the list and the detail take turns on screen.
    private const double SinglePaneBelow = 760;
    private const double ListMinWidth = 260;
    private const double ListMaxWidth = 360;
    private const double PaneGap = 24;

    public NotebookPage()
    {
        NarrowBelow = SinglePaneBelow;
        ViewModel = App.Services.GetRequiredService<NotebookViewModel>();
        InitializeComponent();
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    public NotebookViewModel ViewModel { get; }

    protected override void OnLayoutModeChanged(bool narrow)
    {
        // Side by side, an empty detail card would only say "select an item": show the first one instead.
        // One pane at a time, an item the user did not pick must not hide the list.
        ViewModel.AutoSelectFirst = !narrow;
        if (narrow && ViewModel.SelectionIsAutomatic)
        {
            ViewModel.CloseDetail();
        }

        ViewModel.EnsureSelection();
        UpdatePanes();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await ViewModel.LoadAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(NotebookViewModel.HasDetail) or nameof(NotebookViewModel.HasNoMatches))
        {
            UpdatePanes();
        }
    }

    // Wide: list pane, gap, detail card. Narrow: the list, or the selected item with a back button.
    private void UpdatePanes()
    {
        bool hasDetail = ViewModel.HasDetail;
        bool showList = !IsNarrow || !hasDetail;
        // One empty state at a time (docs/ui-layout.md): with no matching items, the list and the card go and one
        // message under the filters says so.
        bool showCard = hasDetail || (!IsNarrow && !ViewModel.HasNoMatches);
        ListFilters.Visibility = showList ? Visibility.Visible : Visibility.Collapsed;
        ItemsList.Visibility = showList && !ViewModel.HasNoMatches ? Visibility.Visible : Visibility.Collapsed;
        DetailCard.Visibility = showCard ? Visibility.Visible : Visibility.Collapsed;
        DetailPane.Visibility = hasDetail ? Visibility.Visible : Visibility.Collapsed;
        NoSelectionState.Visibility = hasDetail ? Visibility.Collapsed : Visibility.Visible;
        BackButton.Visibility = IsNarrow ? Visibility.Visible : Visibility.Collapsed;

        // Wide: list 2 parts (260-360 px), detail 3 parts. Narrow: whichever pane is shown takes the whole width.
        ListColumn.Width = !IsNarrow ? new GridLength(2, GridUnitType.Star) : showList ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        ListColumn.MinWidth = IsNarrow ? 0 : ListMinWidth;
        ListColumn.MaxWidth = IsNarrow ? double.PositiveInfinity : ListMaxWidth;
        GapColumn.Width = new GridLength(IsNarrow ? 0 : PaneGap);
        DetailColumn.Width = IsNarrow && showList ? new GridLength(0) : new GridLength(IsNarrow ? 1 : 3, GridUnitType.Star);
        Grid.SetColumn(DetailCard, IsNarrow ? 0 : 2);
        Grid.SetColumnSpan(DetailCard, IsNarrow ? 3 : 1);
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => ViewModel.CloseDetail();

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (await Confirmation.AskAsync(XamlRoot, Texts.DeleteItemTitle(ViewModel.DetailTerm), Texts.DeleteItemQuestion, Texts.RemoveConfirm)
            && await ViewModel.DeleteSelectedAsync())
        {
            await App.Services.GetRequiredService<DueCount>().RefreshAsync();
        }
    }
}