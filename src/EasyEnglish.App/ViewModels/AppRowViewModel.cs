using EasyEnglish.App.Settings;

namespace EasyEnglish.App.ViewModels;

// One app in a privacy list or in the running-apps picker; the row control shows its icon (D49).
public sealed class AppRowViewModel(AppIdentity app)
{
    public AppIdentity App { get; } = app ?? throw new ArgumentNullException(nameof(app));

    public string ProcessName => App.ProcessName;

    public string DisplayName => App.DisplayName;

    // List items are announced by screen readers through ToString.
    public override string ToString() => DisplayName;
}