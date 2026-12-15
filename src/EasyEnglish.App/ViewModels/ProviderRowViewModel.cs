using CommunityToolkit.Mvvm.ComponentModel;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.ViewModels;

public sealed record ProviderOption(AiProvider Provider, string Label);

// One configured AI provider in Settings or onboarding. The key is written only when the user types a new one.
public sealed partial class ProviderRowViewModel : ObservableObject
{
    // Decision D34: Claude defaults to Opus 5.5; other providers' models are entered by the user.
    public const string DefaultClaudeModel = "claude-opus-5-5";

    public ProviderRowViewModel(ProviderSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        Provider = setting.Provider;
        Model = setting.Model;
        Endpoint = setting.Endpoint ?? string.Empty;
        HasStoredKey = DpapiKeyStore.HasKey(setting.Provider);
    }

    public static IReadOnlyList<ProviderOption> Options { get; } =
        Enum.GetValues<AiProvider>().Select(p => new ProviderOption(p, Texts.Provider(p))).ToList();

    [ObservableProperty]
    public partial AiProvider Provider { get; set; }

    [ObservableProperty]
    public partial string Model { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Endpoint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewKey { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasStoredKey { get; set; }

    public int ProviderIndex
    {
        get => (int)Provider;
        set
        {
            if (value >= 0 && value != (int)Provider)
            {
                Provider = (AiProvider)value;
                Model = Provider == AiProvider.Anthropic ? DefaultClaudeModel : string.Empty;
                HasStoredKey = DpapiKeyStore.HasKey(Provider);
                OnPropertyChanged();
            }
        }
    }

    public bool NeedsKey => Provider != AiProvider.Ollama;

    public bool AcceptsEndpoint => Provider is AiProvider.OpenAiCompatible or AiProvider.Ollama;

    public ProviderSetting ToSetting() => new()
    {
        Provider = Provider,
        Model = Model.Trim(),
        Endpoint = string.IsNullOrWhiteSpace(Endpoint) ? null : Endpoint.Trim(),
    };

    public void SaveKey()
    {
        if (!string.IsNullOrWhiteSpace(NewKey))
        {
            DpapiKeyStore.SetKey(Provider, NewKey);
            NewKey = string.Empty;
            HasStoredKey = true;
        }
    }

    partial void OnProviderChanged(AiProvider value)
    {
        OnPropertyChanged(nameof(NeedsKey));
        OnPropertyChanged(nameof(AcceptsEndpoint));
    }
}