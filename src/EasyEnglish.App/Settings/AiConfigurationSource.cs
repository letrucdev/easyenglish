using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.Settings;

public sealed class AiConfigurationSource(SettingsStore settings) : IAiConfigurationSource
{
    public Task<AiConfiguration> GetAsync(CancellationToken cancellationToken)
    {
        AppSettings current = settings.Current;
        List<ProviderConfig> providers = [];
        foreach (ProviderSetting row in current.Providers)
        {
            // A row with a bad endpoint is left out rather than sent, with its key, to the SDK's default host.
            EndpointCheck check = ProviderEndpoint.Parse(row.Endpoint, out Uri? endpoint);
            if (!string.IsNullOrWhiteSpace(row.Model) && row.Id is not null && check is EndpointCheck.None or EndpointCheck.Valid)
            {
                providers.Add(new ProviderConfig(row.Id, row.Provider, row.Model.Trim(), endpoint));
            }
        }

        Dictionary<string, ModelPrice> prices = new(Pricing.Defaults, StringComparer.Ordinal);
        foreach ((string model, ModelPrice price) in current.CustomPrices)
        {
            prices[model] = price;
        }

        AiConfiguration configuration = new(providers, current.MonthlyLimitMicroUsd, new LearnerProfile(current.Level, current.Goals), prices);
        return Task.FromResult(configuration);
    }
}