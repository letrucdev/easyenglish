using System.Text.Json;

using EasyEnglish.App.Infrastructure;

using Microsoft.Extensions.Logging;

namespace EasyEnglish.App.Settings;

// Readers on any thread get a snapshot that is never changed afterwards; Update changes a copy and swaps it in.
public sealed class SettingsStore
{
    private readonly Lock gate = new();
    private AppSettings current;

    public SettingsStore(DpapiKeyStore keys, ILogger<SettingsStore> logger)
    {
        current = JsonFile.Load(AppPaths.SettingsFile, SettingsJsonContext.Default.AppSettings, logger, out bool fromFile);
        if (current.AssignMissingProviderIds().Count > 0)
        {
            keys.MoveLegacyKeys(current.Providers);
            JsonFile.Save(AppPaths.SettingsFile, current, SettingsJsonContext.Default.AppSettings);
        }

        // Only a settings file that was read lists every row; defaults standing in for it must not delete keys.
        if (fromFile)
        {
            keys.RemoveOrphans(current.Providers.Select(p => p.Id!));
        }
    }

    public event EventHandler? Changed;

    public AppSettings Current => Volatile.Read(ref current);

    public void Update(Action<AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (gate)
        {
            AppSettings copy = Copy(current);
            change(copy);
            JsonFile.Save(AppPaths.SettingsFile, copy, SettingsJsonContext.Default.AppSettings);
            Volatile.Write(ref current, copy);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static AppSettings Copy(AppSettings settings) =>
        JsonSerializer.Deserialize(JsonSerializer.Serialize(settings, SettingsJsonContext.Default.AppSettings), SettingsJsonContext.Default.AppSettings)!;
}