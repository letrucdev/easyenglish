namespace EasyEnglish.Core.Ai;

public enum AiProvider
{
    Anthropic,
    OpenAiCompatible,
    Gemini,
    Ollama,
}

public static class AiProviderTraits
{
    // Ollama runs models the user pulled, so it has no key, no per-token price and no model list to pick from.
    public static bool IsSelfHosted(this AiProvider provider) => provider == AiProvider.Ollama;

    public static bool NeedsKey(this AiProvider provider) => !provider.IsSelfHosted();

    public static bool IsBilledPerToken(this AiProvider provider) => !provider.IsSelfHosted();

    // D93: no price table ships for these vendors' models, so the user enters what they pay.
    public static bool TakesUserPrices(this AiProvider provider) => provider is AiProvider.OpenAiCompatible or AiProvider.Gemini;

    public static bool TypesModel(this AiProvider provider) => provider.IsSelfHosted();

    public static bool AcceptsEndpoint(this AiProvider provider) => provider is AiProvider.OpenAiCompatible or AiProvider.Ollama;

    public static bool ListsModels(this AiProvider provider) => provider is AiProvider.OpenAiCompatible or AiProvider.Gemini;

    // Anthropic's list is the documented one and an OpenAI-compatible local server may need no key.
    public static bool ListsModelsWithoutKey(this AiProvider provider) => provider is AiProvider.Anthropic or AiProvider.OpenAiCompatible;
}