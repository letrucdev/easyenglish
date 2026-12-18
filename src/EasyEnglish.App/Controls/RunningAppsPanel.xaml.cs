using System.Collections.ObjectModel;

using EasyEnglish.App.Settings;
using EasyEnglish.App.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Controls;

// Lists the apps that have a window open, with search; several can be ticked at once.
public sealed partial class RunningAppsPanel : UserControl
{
    private readonly List<AppRowViewModel> allApps = [];
    private readonly HashSet<AppRowViewModel> selected = [];
    private bool refreshing;

    public RunningAppsPanel()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    public event EventHandler<int>? SelectionCountChanged;

    public ObservableCollection<AppRowViewModel> VisibleApps { get; } = [];

    public IReadOnlyList<AppIdentity> SelectedApps => selected.Select(row => row.App).ToList();

    private async Task LoadAsync()
    {
        IReadOnlyList<AppIdentity> running = await Task.Run(AppIdentity.Running);
        allApps.AddRange(running.Select(app => new AppRowViewModel(app)));
        LoadingPanel.Visibility = Visibility.Collapsed;
        Refresh(string.Empty);
    }

    private void OnSearchChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => Refresh(sender.Text.Trim());

    // Changing the list clears the ListView selection, so the ticked apps are kept here and ticked again.
    private void Refresh(string filter)
    {
        refreshing = true;
        VisibleApps.Clear();
        foreach (AppRowViewModel app in allApps.Where(a => filter.Length == 0
            || a.DisplayName.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || a.ProcessName.Contains(filter, StringComparison.OrdinalIgnoreCase)))
        {
            VisibleApps.Add(app);
        }

        foreach (AppRowViewModel app in VisibleApps.Where(selected.Contains))
        {
            AppsList.SelectedItems.Add(app);
        }

        Empty.Visibility = LoadingPanel.Visibility == Visibility.Collapsed && VisibleApps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        refreshing = false;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing)
        {
            return;
        }

        selected.UnionWith(e.AddedItems.OfType<AppRowViewModel>());
        selected.ExceptWith(e.RemovedItems.OfType<AppRowViewModel>());
        SelectionCountChanged?.Invoke(this, selected.Count);
    }
}