using EasyEnglish.Core.Ai;

using Microsoft.Extensions.AI;

namespace EasyEnglish.Core.Tests.Ai;

internal sealed class FakeChatClient(Func<IEnumerable<ChatMessage>, ChatOptions?, ChatResponse> respond) : IChatClient
{
    public int Calls { get; private set; }

    public ChatOptions? LastOptions { get; private set; }

    public List<ChatMessage> LastMessages { get; } = [];

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastOptions = options;
        LastMessages.Clear();
        LastMessages.AddRange(messages);
        return Task.FromResult(respond(messages, options));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    public static FakeChatClient Returning(string json, long inputTokens = 0, long outputTokens = 0, long cachedTokens = 0) =>
        new((_, _) => new ChatResponse(new ChatMessage(ChatRole.Assistant, json))
        {
            Usage = new UsageDetails
            {
                InputTokenCount = inputTokens,
                OutputTokenCount = outputTokens,
                CachedInputTokenCount = cachedTokens,
            },
        });

    public static FakeChatClient Throwing() => new((_, _) => throw new HttpRequestException("provider down"));
}

internal sealed class FakeChatClientFactory : IChatClientFactory
{
    public Dictionary<AiProvider, FakeChatClient> Clients { get; } = [];

    public HashSet<AiProvider> Unreachable { get; } = [];

    public ProviderClient Create(ProviderConfig config) =>
        new(Clients[config.Provider], new ChatOptions { ModelId = config.Model }, new ChatMessage(ChatRole.System, Prompts.SystemPrompt));

    public Task<bool> IsReachableAsync(ProviderConfig config, CancellationToken cancellationToken) =>
        Task.FromResult(!Unreachable.Contains(config.Provider));

    public void Reset()
    {
    }
}

internal sealed class FixedConfiguration(AiConfiguration configuration) : IAiConfigurationSource
{
    public AiConfiguration Value { get; set; } = configuration;

    public Task<AiConfiguration> GetAsync(CancellationToken cancellationToken) => Task.FromResult(Value);
}