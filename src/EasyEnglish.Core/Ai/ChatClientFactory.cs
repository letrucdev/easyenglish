using System.ClientModel;
using System.Collections.Concurrent;

using Anthropic;

using Microsoft.Extensions.AI;

using OllamaSharp;

using OpenAI;

using BetaMessages = Anthropic.Models.Beta.Messages;

namespace EasyEnglish.Core.Ai;

public sealed record ProviderClient(IChatClient Client, ChatOptions Options, ChatMessage SystemMessage);

public interface IChatClientFactory
{
    ProviderClient Create(ProviderConfig config);

    Task<bool> IsReachableAsync(ProviderConfig config, CancellationToken cancellationToken);

    void Reset();
}

public sealed class SdkChatClientFactory(IApiKeyStore keys) : IChatClientFactory, IDisposable
{
    public const int MaxOutputTokens = 8192;
    public static readonly Uri DefaultOllamaEndpoint = new("http://localhost:11434");

    // Anthropic's guidance for current models: let the server answer a refused request with a fallback model.
    private const string ServerSideFallbackBeta = "server-side-fallback-2026-07-01";

    // OpenAI-compatible local servers (LM Studio) need no key, but the SDK requires a non-empty credential.
    public const string NoKeyPlaceholder = "not-needed";

    private readonly ConcurrentDictionary<ProviderConfig, ProviderClient> clients = new();

    public ProviderClient Create(ProviderConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return clients.GetOrAdd(config, Build);
    }

    public async Task<bool> IsReachableAsync(ProviderConfig config, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (!config.Provider.IsSelfHosted())
        {
            return true;
        }

        OllamaApiClient? ollama = Create(config).Client.GetService<OllamaApiClient>();
        return ollama is not null && await ollama.IsRunningAsync(cancellationToken).ConfigureAwait(false);
    }

    public void Reset()
    {
        foreach (ProviderClient client in clients.Values)
        {
            client.Client.Dispose();
        }

        clients.Clear();
    }

    public void Dispose() => Reset();

    private ProviderClient Build(ProviderConfig config) => config.Provider switch
    {
        AiProvider.Anthropic => BuildAnthropic(config),
        AiProvider.OpenAiCompatible => BuildOpenAi(config),
        AiProvider.Gemini => BuildGemini(config),
        AiProvider.Ollama => BuildOllama(config),
        _ => throw new ArgumentOutOfRangeException(nameof(config), config.Provider, null),
    };

    private ProviderClient BuildAnthropic(ProviderConfig config)
    {
        AnthropicClient anthropic = new() { ApiKey = keys.GetKey(config.Id, config.Provider) };
        IChatClient client = anthropic.Beta.AsIChatClient(config.Model, MaxOutputTokens);
        ChatOptions options = new()
        {
            ModelId = config.Model,
            MaxOutputTokens = MaxOutputTokens,
            Reasoning = new ReasoningOptions { Effort = ReasoningEffort.Low },
            RawRepresentationFactory = _ => new BetaMessages.MessageCreateParams
            {
                Model = config.Model,
                MaxTokens = MaxOutputTokens,
                Messages = [],
                Betas = [ServerSideFallbackBeta],
                Fallbacks = new BetaMessages.Default(),
            },
        };
        ChatMessage system = new(ChatRole.System, [new TextContent(Prompts.SystemPrompt).WithCacheControl((Anthropic.Models.Messages.Ttl?)null)]);
        return new ProviderClient(client, options, system);
    }

    private ProviderClient BuildOpenAi(ProviderConfig config)
    {
        OpenAIClientOptions clientOptions = new();
        if (config.Endpoint is not null)
        {
            clientOptions.Endpoint = config.Endpoint;
        }

        string key = keys.GetKey(config.Id, config.Provider) ?? NoKeyPlaceholder;
        IChatClient client = new OpenAI.Chat.ChatClient(config.Model, new ApiKeyCredential(key), clientOptions).AsIChatClient();
        return new ProviderClient(client, PlainOptions(config), PlainSystemMessage());
    }

    private ProviderClient BuildGemini(ProviderConfig config)
    {
        IChatClient client = new Google.GenAI.Client(apiKey: keys.GetKey(config.Id, config.Provider)).AsIChatClient(config.Model);
        return new ProviderClient(client, PlainOptions(config), PlainSystemMessage());
    }

    private static ProviderClient BuildOllama(ProviderConfig config)
    {
        OllamaApiClient client = new(config.Endpoint ?? DefaultOllamaEndpoint, config.Model);
        return new ProviderClient(client, PlainOptions(config), PlainSystemMessage());
    }

    private static ChatOptions PlainOptions(ProviderConfig config) => new()
    {
        ModelId = config.Model,
        MaxOutputTokens = MaxOutputTokens,
    };

    private static ChatMessage PlainSystemMessage() => new(ChatRole.System, Prompts.SystemPrompt);
}