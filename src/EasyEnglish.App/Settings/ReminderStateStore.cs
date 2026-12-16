using System.Text.Json.Serialization;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.Core.Reminders;

using Microsoft.Extensions.Logging;

namespace EasyEnglish.App.Settings;

// What was last sent (D68): app state, kept apart from the learner's settings. A lost file only means a reminder
// may be sent once more.
public sealed class ReminderStateStore(ILogger<ReminderStateStore> logger)
{
    private readonly Lock gate = new();
    private ReminderState current = JsonFile.Load(AppPaths.ReminderStateFile, ReminderStateJsonContext.Default.ReminderState, logger);

    public ReminderState Current => Volatile.Read(ref current);

    public void Save(ReminderState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        lock (gate)
        {
            JsonFile.Save(AppPaths.ReminderStateFile, state, ReminderStateJsonContext.Default.ReminderState);
            Volatile.Write(ref current, state);
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ReminderState))]
internal sealed partial class ReminderStateJsonContext : JsonSerializerContext;