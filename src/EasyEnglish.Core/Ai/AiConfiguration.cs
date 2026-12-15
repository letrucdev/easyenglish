namespace EasyEnglish.Core.Ai;

public sealed record ProviderConfig(AiProvider Provider, string Model, Uri? Endpoint = null);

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
    string? GetKey(AiProvider provider);
}