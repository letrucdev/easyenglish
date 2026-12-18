using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.Settings;

public sealed class AiConfigurationSource(SettingsStore settings) : IAiConfigurationSource
{
    public Task<AiConfiguration> GetAsync(CancellationToken cancellationToken)
    {
        AppSettings current = settings.Current;
        List<ProviderConfig> providers = current.Providers
            .Select(row => ProviderConfig.TryCreate(row.Id, row.Provider, row.Model, row.Endpoint))
            .OfType<ProviderConfig>()
            .ToList();

        Dictionary<string, ModelPrice> prices = new(Pricing.Defaults, StringComparer.Ordinal);
        foreach ((string model, ModelPrice price) in current.CustomPrices)
        {
            prices[model] = price;
        }

        AiConfiguration configuration = new(providers, current.MonthlyLimitMicroUsd, new LearnerProfile(current.Level, current.Goals), prices);
        return Task.FromResult(configuration);
    }
}
