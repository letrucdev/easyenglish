using System.ComponentModel;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace EasyEnglish.App.Pages;

public sealed partial class NotebookPage : Page
{
    // Below this width the list and the detail take turns on screen.
    private const double SinglePaneBelow = 760;
    private const double ListWidth = 340;

    private bool isNarrow;

    public NotebookPage()
    {
        ViewModel = App.Services.GetRequiredService<NotebookViewModel>();
        InitializeComponent();
        Responsive.Track(this, LayoutRoot, SinglePaneBelow, narrow =>
        {
            isNarrow = narrow;
            UpdatePanes();
        });
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    public NotebookViewModel ViewModel { get; }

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
        if (e.PropertyName == nameof(NotebookViewModel.HasDetail))
        {
            UpdatePanes();
        }
    }

    // Wide: list and detail side by side. Narrow: the list, or the selected item with a back button.
    private void UpdatePanes()
    {
        bool hasDetail = ViewModel.HasDetail;
        bool showList = !isNarrow || !hasDetail;
        ListPane.Visibility = showList ? Visibility.Visible : Visibility.Collapsed;
        DetailPane.Visibility = hasDetail ? Visibility.Visible : Visibility.Collapsed;
        NoSelectionPanel.Visibility = !isNarrow && !hasDetail ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = isNarrow ? Visibility.Visible : Visibility.Collapsed;

        ListColumn.Width = isNarrow ? (showList ? new GridLength(1, GridUnitType.Star) : new GridLength(0)) : new GridLength(ListWidth);
        DetailColumn.Width = isNarrow && showList ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        Grid.SetColumn(DetailPane, isNarrow ? 0 : 1);
        Grid.SetColumnSpan(DetailPane, isNarrow ? 2 : 1);
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => ViewModel.CloseDetail();

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (await Confirmation.AskAsync(XamlRoot, Texts.DeleteItemTitle(ViewModel.DetailTerm), Texts.Get("DeleteItemQuestion"), Texts.Get("DeleteItemConfirm"))
            && await ViewModel.DeleteSelectedAsync())
        {
            await App.RefreshDueCountAsync();
        }
    }
}