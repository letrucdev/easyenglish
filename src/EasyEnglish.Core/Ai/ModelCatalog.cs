using System.ClientModel;
using System.Text.RegularExpressions;

using OpenAI;
using OpenAI.Models;

namespace EasyEnglish.Core.Ai;

// How a model is presented in the picker: fast and cheap models are enough for translation and come first.
public enum ModelTier
{
    FastAndCheap,
    Balanced,
    Strongest,
}

public sealed record ModelOption(string Id, ModelTier Tier);

public interface IModelCatalog
{
    Task<IReadOnlyList<ModelOption>> ListAsync(AiProvider provider, string? apiKey, Uri? endpoint, CancellationToken cancellationToken);
}

// Models offered in Settings. Claude models are listed from the documentation; other providers are asked for their list.
public sealed partial class ModelCatalog : IModelCatalog
{
    public static IReadOnlyList<ModelOption> ClaudeModels { get; } =
    [
        new(ClaudeModelIds.Haiku, ModelTier.FastAndCheap),
        new(ClaudeModelIds.Sonnet, ModelTier.Balanced),
        new(ClaudeModelIds.Opus, ModelTier.Balanced),
        new(ClaudeModelIds.Fable, ModelTier.Strongest),
    ];

    private const string GeminiModelPrefix = "models/";
    private const string GeminiChatAction = "generateContent";

    private static readonly string[] FastMarkers = ["haiku", "nano", "mini", "flash", "lite", "small"];
    private static readonly string[] StrongMarkers = ["opus", "fable", "-pro", "ultra", "large"];

    // Embedding, speech, image, video and moderation models cannot translate text.
    private static readonly string[] NonChatMarkers =
        ["embed", "tts", "whisper", "dall-e", "image", "imagen", "veo", "audio", "realtime", "moderation", "transcribe", "search", "davinci", "babbage", "sora", "aqa", "robotics", "computer-use", "codex"];

    public async Task<IReadOnlyList<ModelOption>> ListAsync(AiProvider provider, string? apiKey, Uri? endpoint, CancellationToken cancellationToken)
    {
        return provider switch
        {
            AiProvider.Anthropic => ClaudeModels,
            AiProvider.OpenAiCompatible => Rank(await ListOpenAiAsync(apiKey, endpoint, cancellationToken).ConfigureAwait(false)),
            AiProvider.Gemini => Rank(await ListGeminiAsync(apiKey, cancellationToken).ConfigureAwait(false)),
            _ => [],
        };
    }

    internal static ModelTier Classify(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        string lower = id.ToLowerInvariant();
        return FastMarkers.Any(lower.Contains) ? ModelTier.FastAndCheap
            : StrongMarkers.Any(lower.Contains) ? ModelTier.Strongest
            : ModelTier.Balanced;
    }

    // Drops models that cannot chat and dated snapshots of a listed model; fast models first, newest names first.
    internal static IReadOnlyList<ModelOption> Rank(IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        HashSet<string> unique = ids.Where(id => !NonChatMarkers.Any(id.ToLowerInvariant().Contains)).ToHashSet(StringComparer.Ordinal);
        return unique
            .Where(id => DatedSnapshot().Match(id) is not { Success: true } match || !unique.Contains(id[..match.Index]))
            .Select(id => new ModelOption(id, Classify(id)))
            .OrderBy(m => m.Tier)
            .ThenByDescending(m => m.Id, StringComparer.Ordinal)
            .ToList();
    }

    private static async Task<IEnumerable<string>> ListOpenAiAsync(string? apiKey, Uri? endpoint, CancellationToken cancellationToken)
    {
        OpenAIClientOptions options = new();
        if (endpoint is not null)
        {
            options.Endpoint = endpoint;
        }

        OpenAIModelClient client = new(new ApiKeyCredential(string.IsNullOrWhiteSpace(apiKey) ? SdkChatClientFactory.NoKeyPlaceholder : apiKey), options);
        ClientResult<OpenAIModelCollection> models = await client.GetModelsAsync(cancellationToken).ConfigureAwait(false);
        return models.Value.Select(m => m.Id);
    }

    private static async Task<IEnumerable<string>> ListGeminiAsync(string? apiKey, CancellationToken cancellationToken)
    {
        using Google.GenAI.Client client = new(apiKey: apiKey);
        List<string> ids = [];
        await foreach (Google.GenAI.Types.Model model in (await client.Models.ListAsync(null, cancellationToken).ConfigureAwait(false)).WithCancellation(cancellationToken))
        {
            if (model.Name is string name && model.SupportedActions?.Contains(GeminiChatAction) == true)
            {
                ids.Add(name.StartsWith(GeminiModelPrefix, StringComparison.Ordinal) ? name[GeminiModelPrefix.Length..] : name);
            }
        }

        return ids;
    }

    [GeneratedRegex(@"-\d{4}-\d{2}-\d{2}$")]
    private static partial Regex DatedSnapshot();
}