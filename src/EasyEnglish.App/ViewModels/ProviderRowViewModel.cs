using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.ViewModels;

public sealed record ProviderOption(AiProvider Provider, string Label);

// One entry of the model picker; the tier label makes the fast, cheap models stand out.
public sealed record ModelChoice(string Id, string TierLabel)
{
    public override string ToString() => Id;
}

// One configured AI provider in Settings or onboarding. The key is written only when the user types a new one.
public sealed partial class ProviderRowViewModel : ObservableObject
{
    // Fast and cheap is enough for translation, so new rows start with the first model of that tier (D34 revised).
    public static readonly string DefaultClaudeModel = ModelCatalog.ClaudeModels[0].Id;

    private readonly IModelCatalog catalog;
    // Each load gets a number; a slower, older load that finishes later is ignored.
    private int modelsLoadNumber;

    public ProviderRowViewModel(ProviderSetting setting, IModelCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(setting);
        this.catalog = catalog;
        Provider = setting.Provider;
        Endpoint = setting.Endpoint ?? string.Empty;
        Model = setting.Model;
        RefreshKeyState();
        _ = LoadModelsAsync();
    }

    public static IReadOnlyList<ProviderOption> Options { get; } =
        Enum.GetValues<AiProvider>().Select(p => new ProviderOption(p, Texts.Provider(p))).ToList();

    public ObservableCollection<ModelChoice> Models { get; } = [];

    [ObservableProperty]
    public partial AiProvider Provider { get; set; }

    [ObservableProperty]
    public partial string Model { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int SelectedModelIndex { get; set; } = -1;

    [ObservableProperty]
    public partial string Endpoint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewKey { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasStoredKey { get; set; }

    [ObservableProperty]
    public partial string StoredKeyHint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsChangingKey { get; set; }

    [ObservableProperty]
    public partial bool IsLoadingModels { get; set; }

    [ObservableProperty]
    public partial string ModelsMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsDefault { get; set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    public string ProviderName => Texts.Provider(Provider);

    public string ModelDescription => ModelsMessage.Length > 0 ? ModelsMessage : Texts.Get(TypesModel ? "ModelTypedHint" : "ModelPickHint");

    // One line under the provider name: which model, and whether it can be used yet.
    public string Summary => string.Join(" · ", new[] { Model, KeyStatus }.Where(s => s.Length > 0));

    private string KeyStatus => !NeedsKey ? Texts.Get("ProviderRunsLocally") : HasStoredKey ? Texts.Get("ProviderKeySaved") : Texts.Get("ProviderKeyMissing");

    public int ProviderIndex
    {
        get => (int)Provider;
        set
        {
            if (value >= 0 && value != (int)Provider)
            {
                Provider = (AiProvider)value;
                Model = Provider == AiProvider.Anthropic ? DefaultClaudeModel : string.Empty;
                IsChangingKey = false;
                NewKey = string.Empty;
                RefreshKeyState();
                OnPropertyChanged();
                _ = LoadModelsAsync();
            }
        }
    }

    public bool NeedsKey => Provider != AiProvider.Ollama;

    public bool AcceptsEndpoint => Provider is AiProvider.OpenAiCompatible or AiProvider.Ollama;

    // Local Ollama models are whatever the user pulled, so the name is typed (owner's request).
    public bool TypesModel => Provider == AiProvider.Ollama;

    public bool PicksModel => !TypesModel;

    public bool CanRefreshModels => Provider is AiProvider.OpenAiCompatible or AiProvider.Gemini;

    public bool ShowsRefreshModels => CanRefreshModels && !IsLoadingModels;

    public bool CanPickModel => !IsLoadingModels;

    public bool ShowsKeyInput => NeedsKey && (!HasStoredKey || IsChangingKey);

    public bool ShowsStoredKey => NeedsKey && HasStoredKey && !IsChangingKey;

    public ProviderSetting ToSetting() => new()
    {
        Provider = Provider,
        Model = Model.Trim(),
        Endpoint = string.IsNullOrWhiteSpace(Endpoint) ? null : Endpoint.Trim(),
    };

    [RelayCommand]
    public void SaveKey()
    {
        if (!string.IsNullOrWhiteSpace(NewKey))
        {
            DpapiKeyStore.SetKey(Provider, NewKey);
            NewKey = string.Empty;
            IsChangingKey = false;
            RefreshKeyState();
            if (CanRefreshModels)
            {
                _ = LoadModelsAsync();
            }
        }
    }

    [RelayCommand]
    private void ChangeKey() => IsChangingKey = true;

    [RelayCommand]
    private void CancelKeyChange()
    {
        NewKey = string.Empty;
        IsChangingKey = false;
    }

    [RelayCommand]
    private void RemoveKey()
    {
        DpapiKeyStore.SetKey(Provider, null);
        NewKey = string.Empty;
        IsChangingKey = false;
        RefreshKeyState();
    }

    [RelayCommand]
    private Task RefreshModelsAsync() => LoadModelsAsync();

    private async Task LoadModelsAsync()
    {
        int loadNumber = ++modelsLoadNumber;
        AiProvider provider = Provider;
        ModelsMessage = string.Empty;
        IsLoadingModels = false;
        if (TypesModel)
        {
            FillModels([]);
            return;
        }

        string? key = string.IsNullOrWhiteSpace(NewKey) ? new DpapiKeyStore().GetKey(provider) : NewKey.Trim();
        if (provider != AiProvider.Anthropic && provider != AiProvider.OpenAiCompatible && key is null)
        {
            FillModels([]);
            ModelsMessage = Texts.Get("ModelsNeedKey");
            return;
        }

        IsLoadingModels = true;
        try
        {
            Uri? endpoint = Uri.TryCreate(Endpoint, UriKind.Absolute, out Uri? parsed) ? parsed : null;
            IReadOnlyList<ModelOption> models = await catalog.ListAsync(provider, key, endpoint, CancellationToken.None);
            if (loadNumber == modelsLoadNumber)
            {
                FillModels(models);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Wrong key, no network or an endpoint without a model list: keep the saved model selectable.
            if (loadNumber == modelsLoadNumber)
            {
                FillModels([]);
                ModelsMessage = Texts.Get("ModelsLoadFailed");
            }
        }
        finally
        {
            if (loadNumber == modelsLoadNumber)
            {
                IsLoadingModels = false;
            }
        }
    }

    private void FillModels(IReadOnlyList<ModelOption> models)
    {
        string current = Model;
        Models.Clear();
        foreach (ModelOption model in models)
        {
            Models.Add(new ModelChoice(model.Id, Texts.ModelTier(model.Tier)));
        }

        if (current.Length > 0 && PicksModel && Models.All(m => m.Id != current))
        {
            Models.Add(new ModelChoice(current, string.Empty));
        }

        if (current.Length == 0 && PicksModel && Models.Count > 0)
        {
            current = Models[0].Id;
        }

        Model = current;
        SelectedModelIndex = Models.ToList().FindIndex(m => m.Id == current);
    }

    private void RefreshKeyState()
    {
        HasStoredKey = DpapiKeyStore.HasKey(Provider);
        StoredKeyHint = HasStoredKey ? Texts.StoredKeyHint(new DpapiKeyStore().GetKey(Provider)) : string.Empty;
    }

    partial void OnModelChanged(string value) => OnPropertyChanged(nameof(Summary));

    partial void OnModelsMessageChanged(string value) => OnPropertyChanged(nameof(ModelDescription));

    partial void OnSelectedModelIndexChanged(int value)
    {
        if (value >= 0 && value < Models.Count)
        {
            Model = Models[value].Id;
        }
    }

    partial void OnProviderChanged(AiProvider value)
    {
        OnPropertyChanged(nameof(ProviderName));
        OnPropertyChanged(nameof(ModelDescription));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(NeedsKey));
        OnPropertyChanged(nameof(AcceptsEndpoint));
        OnPropertyChanged(nameof(TypesModel));
        OnPropertyChanged(nameof(PicksModel));
        OnPropertyChanged(nameof(CanRefreshModels));
        OnPropertyChanged(nameof(ShowsRefreshModels));
        OnPropertyChanged(nameof(ShowsKeyInput));
        OnPropertyChanged(nameof(ShowsStoredKey));
    }

    partial void OnIsLoadingModelsChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowsRefreshModels));
        OnPropertyChanged(nameof(CanPickModel));
    }

    partial void OnHasStoredKeyChanged(bool value)
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(ShowsKeyInput));
        OnPropertyChanged(nameof(ShowsStoredKey));
    }

    partial void OnIsChangingKeyChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowsKeyInput));
        OnPropertyChanged(nameof(ShowsStoredKey));
    }
}