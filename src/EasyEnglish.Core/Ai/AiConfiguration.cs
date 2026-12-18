namespace EasyEnglish.Core.Ai;

// Id is the provider row's stable id; its API key is stored under it (D70).
public sealed record ProviderConfig(string Id, AiProvider Provider, string Model, Uri? Endpoint = null)
{
    private const char TagSeparator = ':';
    private const string CloudTag = "cloud";
    private const string CloudTagSuffix = "-cloud";

    // A row without a model or with a bad endpoint is left out rather than sent, with its key, to the SDK's default host;
    // an endpoint left from another vendor is ignored where the vendor takes none.
    public static ProviderConfig? TryCreate(string? id, AiProvider provider, string? model, string? endpointText) =>
        id is not null && !string.IsNullOrWhiteSpace(model) && ProviderEndpoint.TryGetUsable(provider.AcceptsEndpoint() ? endpointText : null, out Uri? endpoint)
            ? new ProviderConfig(id, provider, model.Trim(), endpoint)
            : null;

    // D71: private text may only reach an Ollama server on this machine running a model on this machine.
    public bool KeepsTextOnDevice =>
        Provider.IsSelfHosted() && (Endpoint is null || Endpoint.IsLoopback) && !IsOllamaCloudModel(Model);

    // Ollama cloud models carry the "cloud" tag and run on ollama.com: https://docs.ollama.com/cloud/models.md
    private static bool IsOllamaCloudModel(string model)
    {
        int separator = model.LastIndexOf(TagSeparator);
        if (separator < 0)
        {
            return false;
        }

        string tag = model[(separator + 1)..];
        return tag.Equals(CloudTag, StringComparison.OrdinalIgnoreCase) || tag.EndsWith(CloudTagSuffix, StringComparison.OrdinalIgnoreCase);
    }
}

// Providers are tried in order; the first is the default. Prices are keyed by model id.
public sealed record AiConfiguration(
    IReadOnlyList<ProviderConfig> Providers,
    long? MonthlyLimitMicroUsd,
    LearnerProfile Profile,
    IReadOnlyDictionary<string, ModelPrice> Prices);

public interface IAiConfigurationSource
{
    Task<AiConfiguration> GetAsync(CancellationToken cancellationToken);
}

public interface IApiKeyStore
{
    string? GetKey(string providerId, AiProvider provider);
}