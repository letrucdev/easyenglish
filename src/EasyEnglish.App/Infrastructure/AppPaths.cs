using Windows.Storage;

namespace EasyEnglish.App.Infrastructure;

public static class AppPaths
{
    public static string DataFolder { get; } = ApplicationData.Current.LocalFolder.Path;

    public static string DatabaseFile { get; } = Path.Combine(DataFolder, "easyenglish.db");

    public static string SettingsFile { get; } = Path.Combine(DataFolder, "settings.json");

    public static string KeysFolder { get; } = Path.Combine(DataFolder, "keys");

    public static string LogFile { get; } = Path.Combine(DataFolder, "logs", "app.log");
}