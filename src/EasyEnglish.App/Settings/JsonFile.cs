using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Microsoft.Extensions.Logging;

namespace EasyEnglish.App.Settings;

// One JSON file of app data, written whole through a temporary file so an interrupted write never leaves half a file.
internal static partial class JsonFile
{
    private const string TemporarySuffix = ".tmp";

    public static T Load<T>(string path, JsonTypeInfo<T> type, ILogger logger)
        where T : new()
    {
        if (!File.Exists(path))
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), type) ?? new T();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // A damaged or locked file must not stop the app from starting; defaults are used instead.
            LogLoadFailed(logger, path, exception);
            return new T();
        }
    }

    public static void Save<T>(string path, T value, JsonTypeInfo<T> type)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + TemporarySuffix;
        File.WriteAllText(temporary, JsonSerializer.Serialize(value, type));
        File.Move(temporary, path, overwrite: true);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Path} could not be read; defaults are used.")]
    private static partial void LogLoadFailed(ILogger logger, string path, Exception exception);
}