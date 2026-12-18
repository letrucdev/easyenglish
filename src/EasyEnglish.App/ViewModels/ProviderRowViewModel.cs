using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.ViewModels;


// One entry of the model picker; the tier label makes the fast, cheap models stand out.
public sealed record ModelChoice(string Id, string TierLabel)
{
    public override string ToString() => Id;
}

// One configured AI provider in Settings or onboarding. The key is written only when the user types a new one.
public sealed partial class ProviderRowViewModel : ObservableObject
{
    // Fast and cheap is enough for translation, so new rows start with the first model of that tier (D34 revised).
    public const string DefaultClaudeModel = ClaudeModelIds.Haiku;

    private readonly IModelCatalog catalog;
    private readonly DpapiKeyStore keys;
    private readonly SettingsStore settings;
    private readonly string id;
    // Each load gets a number; a slower, older load that finishes later is ignored.
    private int modelsLoadNumber;

    public ProviderRowViewModel(ProviderSetting setting, IModelCatalog catalog, DpapiKeyStore keys, SettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(setting);
        this.catalog = catalog;
        this.keys = keys;
        this.settings = settings;
        id = setting.Id ?? ProviderSetting.NewId();
        Provider = setting.Provider;
        Endpoint = setting.Endpoint ?? string.Empty;
        Model = setting.Model;
        RefreshKeyState();
        LoadModelsAsync().Forget();
    }

    public static ProviderRowViewModel CreateDefault(IModelCatalog catalog, DpapiKeyStore keys, SettingsStore settings) =>
        new(new ProviderSetting { Provider = AiProvider.Anthropic, Model = DefaultClaudeModel }, catalog, keys, settings);

    public static IReadOnlyList<ChoiceItem> Options { get; } =
        Enum.GetValues<AiProvider>().Select(p => (ChoiceItem)new Choice<AiProvider>(p, Texts.Provider(p))).ToList();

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

    public string ModelDescription => ModelsMessage.Length > 0 ? ModelsMessage : (TypesModel ? Texts.ModelTypedHint : Texts.ModelPickHint);

    // One line under the provider name: which model, and whether it can be used yet.
    public string Summary => Texts.JoinPairs(new[] { Model, KeyStatus }.Where(s => s.Length > 0));

    private string KeyStatus => !NeedsKey ? Texts.ProviderRunsLocally : HasStoredKey ? Texts.ProviderKeySaved : Texts.ProviderKeyMissing;

    public int ProviderIndex
    {
        get => Choices.IndexOf(Options, Provider);
        set
        {
            if (Choices.ValueAt(Options, value, Provider) is AiProvider chosen && chosen != Provider)
            {
                Provider = chosen;
                Model = Provider == AiProvider.Anthropic ? DefaultClaudeModel : string.Empty;
                IsChangingKey = false;
                NewKey = string.Empty;
                RefreshKeyState();
                OnPropertyChanged();
                LoadModelsAsync().Forget();
            }
        }
    }

    // D93: what this row's model costs, in USD per million tokens; NaN (an empty box) while no price is entered.
    public bool TakesPrices => Provider.TakesUserPrices();

    public double InputPriceUsd
    {
        get => CurrentPrice is ModelPrice price ? (double)Pricing.ToUsd(price.Input) : double.NaN;
        set => SetPrice(value, OutputPriceUsd);
    }

    public double OutputPriceUsd
    {
        get => CurrentPrice is ModelPrice price ? (double)Pricing.ToUsd(price.Output) : double.NaN;
        set => SetPrice(InputPriceUsd, value);
    }

    private ModelPrice? CurrentPrice => settings.Current.CustomPrices.GetValueOrDefault(Model.Trim());

    public bool NeedsKey => Provider.NeedsKey();

    public bool AcceptsEndpoint => Provider.AcceptsEndpoint();

    // Local Ollama models are whatever the user pulled, so the name is typed (owner's request).
    public bool TypesModel => Provider.TypesModel();

    public bool PicksModel => !TypesModel;

    public bool CanRefreshModels => Provider.ListsModels();

    public bool ShowsRefreshModels => CanRefreshModels && !IsLoadingModels;

    public bool CanPickModel => !IsLoadingModels;

    public bool ShowsKeyInput => NeedsKey && (!HasStoredKey || IsChangingKey);

    public bool ShowsStoredKey => NeedsKey && HasStoredKey && !IsChangingKey;

    // Shown under the endpoint box; a row with a bad endpoint is not used until it is fixed.
    public string EndpointError => ProviderEndpoint.Parse(Endpoint, out _) switch
    {
        EndpointCheck.Invalid => Texts.EndpointInvalid,
        EndpointCheck.NeedsHttps => Texts.EndpointNeedsHttps,
        _ => string.Empty,
    };

    // Raised after the row's key was saved, replaced or removed.
    public event EventHandler? KeyChanged;

    public ProviderSetting ToSetting() => new()
    {
        Id = id,
        Provider = Provider,
        Model = Model.Trim(),
        Endpoint = string.IsNullOrWhiteSpace(Endpoint) ? null : Endpoint.Trim(),
    };

    // The row was removed after the user confirmed (D50): its keys go with it.
    public void ForgetKeys() => keys.RemoveRow(id);

    [RelayCommand]
    public void SaveKey()
    {
        if (!string.IsNullOrWhiteSpace(NewKey))
        {
            keys.SetKey(id, Provider, NewKey);
            NewKey = string.Empty;
            IsChangingKey = false;
            RefreshKeyState();
            KeyChanged?.Invoke(this, EventArgs.Empty);
            if (CanRefreshModels)
            {
                LoadModelsAsync().Forget();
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
        keys.SetKey(id, Provider, null);
        NewKey = string.Empty;
        IsChangingKey = false;
        RefreshKeyState();
        KeyChanged?.Invoke(this, EventArgs.Empty);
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

        string? key = string.IsNullOrWhiteSpace(NewKey) ? keys.GetKey(id, Provider) : NewKey.Trim();
        if (!provider.ListsModelsWithoutKey() && key is null)
        {
            FillModels([]);
            ModelsMessage = Texts.ModelsNeedKey;
            return;
        }

        // The endpoint box already shows the error; no key leaves for an address that failed the check (D85).
        if (!ProviderEndpoint.TryGetUsable(Endpoint, out Uri? endpoint))
        {
            FillModels([]);
            return;
        }

        IsLoadingModels = true;
        try
        {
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
                ModelsMessage = Texts.ModelsLoadFailed;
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

    private void SetPrice(double input, double output)
    {
        string model = Model.Trim();
        bool unchanged = SamePrice(input, InputPriceUsd) && SamePrice(output, OutputPriceUsd);
        if (model.Length == 0 || unchanged)
        {
            return;
        }

        settings.Update(s =>
        {
            if (double.IsNaN(input) && double.IsNaN(output))
            {
                s.CustomPrices.Remove(model);
            }
            else
            {
                s.CustomPrices[model] = Pricing.FromUsdPerMillion(ToUsd(input), ToUsd(output));
            }
        });
        OnPropertyChanged(nameof(InputPriceUsd));
        OnPropertyChanged(nameof(OutputPriceUsd));
    }

    // An empty box stands for no price; the number box writes NaN back for it, which must not count as a change.
    private static bool SamePrice(double a, double b) => (double.IsNaN(a) && double.IsNaN(b)) || a.Equals(b);

    private static decimal ToUsd(double value) => double.IsNaN(value) || value < 0 ? 0 : (decimal)value;

    private void RefreshKeyState()
    {
        HasStoredKey = keys.HasKey(id, Provider);
        StoredKeyHint = HasStoredKey ? Texts.StoredKeyHint(keys.GetKey(id, Provider)) : string.Empty;
    }

    partial void OnModelChanged(string value)
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(InputPriceUsd));
        OnPropertyChanged(nameof(OutputPriceUsd));
    }

    partial void OnModelsMessageChanged(string value) => OnPropertyChanged(nameof(ModelDescription));

    partial void OnEndpointChanged(string value) => OnPropertyChanged(nameof(EndpointError));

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
        OnPropertyChanged(nameof(TakesPrices));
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