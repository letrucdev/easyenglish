using System.Text.Json;

using EasyEnglish.App.Infrastructure;

namespace EasyEnglish.App.Settings;

public sealed class SettingsStore
{
    private readonly Lock gate = new();
    private readonly AppSettings current;

    public SettingsStore()
    {
        current = Load();
    }

    public event EventHandler? Changed;

    public AppSettings Current
    {
        get
        {
            lock (gate)
            {
                return current;
            }
        }
    }

    public void Update(Action<AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (gate)
        {
            change(current);
            Directory.CreateDirectory(AppPaths.DataFolder);
            File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(current, SettingsJsonContext.Default.AppSettings));
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static AppSettings Load()
    {
        if (!File.Exists(AppPaths.SettingsFile))
        {
            return new AppSettings();
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(AppPaths.SettingsFile), SettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (JsonException)
        {
            // A damaged settings file must not stop the app from starting; defaults are used instead.
            return new AppSettings();
        }
    }
}