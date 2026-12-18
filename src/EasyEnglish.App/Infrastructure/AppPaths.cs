using Windows.Storage;

namespace EasyEnglish.App.Infrastructure;

public static class AppPaths
{
    public static string DataFolder { get; } = ApplicationData.Current.LocalFolder.Path;

    public static string DatabaseFile { get; } = Path.Combine(DataFolder, "easyenglish.db");

    public static string SettingsFile { get; } = Path.Combine(DataFolder, "settings.json");

    public static string ReminderStateFile { get; } = Path.Combine(DataFolder, "reminder-state.json");

    public static string KeysFolder { get; } = Path.Combine(DataFolder, "keys");

    public static string LogFile { get; } = Path.Combine(DataFolder, "logs", "app.log");

    public const string AppIconFile = "Assets/AppIcon.ico";

    public static Uri AppIconUri { get; } = new($"ms-appx:///{AppIconFile}");

    // AppWindow.SetIcon takes a fully qualified path: https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.windowing.appwindow.seticon
    public static string AppIconPath { get; } = Path.Combine(AppContext.BaseDirectory, AppIconFile);

    // Shipped read-only with the package; built by tools/build-dictionary.ps1.
    public static string DictionaryFile { get; } = Path.Combine(AppContext.BaseDirectory, "Assets", "Dictionary", Core.Dictionary.DictionarySchema.FileName);
}