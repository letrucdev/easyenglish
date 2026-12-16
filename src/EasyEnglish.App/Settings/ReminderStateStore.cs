using System.Text.Json;
using System.Text.Json.Serialization;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.Core.Reminders;

namespace EasyEnglish.App.Settings;

// What was last sent (D68): app state, kept apart from the learner's settings.
public sealed class ReminderStateStore
{
    private readonly Lock gate = new();
    private ReminderState current = Load();

    public ReminderState Current
    {
        get
        {
            lock (gate)
            {
                return current;
            }
        }
    }

    public void Save(ReminderState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        lock (gate)
        {
            current = state;
            Directory.CreateDirectory(AppPaths.DataFolder);
            File.WriteAllText(AppPaths.ReminderStateFile, JsonSerializer.Serialize(state, ReminderStateJsonContext.Default.ReminderState));
        }
    }

    private static ReminderState Load()
    {
        try
        {
            return File.Exists(AppPaths.ReminderStateFile)
                ? JsonSerializer.Deserialize(File.ReadAllText(AppPaths.ReminderStateFile), ReminderStateJsonContext.Default.ReminderState) ?? new ReminderState()
                : new ReminderState();
        }
        catch (JsonException)
        {
            // A damaged file only means a reminder may be sent once more.
            return new ReminderState();
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ReminderState))]
internal sealed partial class ReminderStateJsonContext : JsonSerializerContext;