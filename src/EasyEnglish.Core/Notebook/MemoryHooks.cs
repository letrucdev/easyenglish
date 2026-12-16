using System.Text.Json;

using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;

namespace EasyEnglish.Core.Notebook;

public static class MemoryHooks
{
    // The hook asked for later wins over the one that came with the first explanation.
    public static string? Latest(NotebookItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Read(item.MemoryHookJson)?.Hook is { Length: > 0 } hook ? hook : FromExplanation(item);
    }

    public static MemoryHook? Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MemoryHook>(json, AnalysisService.SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FromExplanation(NotebookItem item)
    {
        if (item.Kind is not (ItemKind.Word or ItemKind.Phrase) || string.IsNullOrWhiteSpace(item.ExplanationJson))
        {
            return null;
        }

        try
        {
            string? hook = JsonSerializer.Deserialize<WordInContext>(item.ExplanationJson, AnalysisService.SerializerOptions)?.MemoryHook;
            return string.IsNullOrWhiteSpace(hook) ? null : hook;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}