using CommunityToolkit.Mvvm.ComponentModel;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Capture;

using Microsoft.UI.Xaml.Media;

namespace EasyEnglish.App.ViewModels;

// One app in a privacy list or in the running-apps picker.
public sealed partial class AppRowViewModel : ObservableObject
{
    private const string ExeExtension = ProcessRules.ExeSuffix;

    public AppRowViewModel(AppIdentity app)
    {
        ArgumentNullException.ThrowIfNull(app);
        App = app;
        LoadIconAsync().Forget();
    }

    public AppIdentity App { get; }

    public string ProcessName => App.ProcessName;

    public string DisplayName => App.DisplayName;

    public string FileName => App.ExePath is null ? App.ProcessName + ExeExtension : Path.GetFileName(App.ExePath);

    [ObservableProperty]
    public partial ImageSource? Icon { get; set; }

    public bool HasIcon => Icon is not null;

    // List items are announced by screen readers through ToString.
    public override string ToString() => DisplayName;

    partial void OnIconChanged(ImageSource? value) => OnPropertyChanged(nameof(HasIcon));

    private async Task LoadIconAsync() => Icon = await AppIcons.LoadAsync(App.ExePath);
}