using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace EasyEnglish.Core.Ai;

public enum AnalysisStatus
{
    Success,
    NoProviderConfigured,
    PrivateNeedsOllama,
    BudgetExceeded,
    ProviderUnreachable,
    Failed,
}

public sealed record AnalysisOptions(ExplanationDepth Depth, bool PrivateSource);

public sealed record AnalysisResult<T>(AnalysisStatus Status, T? Value, ProviderConfig? Provider, bool FromCache)
    where T : class;

public static class AnalysisResult
{
    public static AnalysisResult<T> Failure<T>(AnalysisStatus status)
        where T : class => new(status, null, null, false);
}

public sealed partial class AnalysisService(
    IDbContextFactory<EasyEnglishDbContext> contextFactory,
    IChatClientFactory clientFactory,
    IAiConfigurationSource configurationSource,
    TimeProvider clock,
    ILogger<AnalysisService> logger)
{
    private const int ParseAttempts = 2;

    public static JsonSerializerOptions SerializerOptions { get; } = CreateSerializerOptions();

    public Task<AnalysisResult<WordInContext>> ExplainWordAsync(string word, string sentence, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<WordInContext>(AnalysisTask.ExplainWord, word, sentence, options, cancellationToken);

    public Task<AnalysisResult<SentenceAnalysis>> AnalyzeSentenceAsync(string sentence, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<SentenceAnalysis>(AnalysisTask.AnalyzeSentence, sentence, null, options, cancellationToken);

    public Task<AnalysisResult<ParagraphTranslation>> TranslateParagraphAsync(string text, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<ParagraphTranslation>(AnalysisTask.TranslateParagraph, text, null, options, cancellationToken);

    // Decision D22: an often-forgotten item gets a hook from a new angle; the previous hook is passed as context.
    public Task<AnalysisResult<MemoryHook>> CreateMemoryHookAsync(string term, string meaning, string? previousHook, AnalysisOptions options, CancellationToken cancellationToken = default)
    {
        string context = string.IsNullOrWhiteSpace(previousHook)
            ? $"Meaning: {meaning}"
            : $"Meaning: {meaning}\nPrevious hook: {previousHook}";
        return RunAsync<MemoryHook>(AnalysisTask.MemoryHook, term, context, options, cancellationToken);
    }

    public async Task<long> GetMonthlySpendMicroUsdAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset monthStart = CurrentMonthStart();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.AiUsage.Where(u => u.CreatedAt >= monthStart).SumAsync(u => u.CostMicroUsd, cancellationToken);
    }

    public async Task ClearCacheAsync(CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.AiResults.ExecuteDeleteAsync(cancellationToken);
    }

    public static string CacheKey(AnalysisTask task, ProviderConfig provider, LearnerProfile profile, ExplanationDepth depth, string text, string? context)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(profile);
        string material = string.Join(
            '\u001F',
            task,
            Prompts.Version,
            provider.Provider,
            provider.Model,
            profile.Level,
            (int)profile.Goals,
            depth,
            TermNormalizer.Normalize(text),
            TermNormalizer.Normalize(context ?? string.Empty));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
    }

    private async Task<AnalysisResult<T>> RunAsync<T>(AnalysisTask task, string text, string? context, AnalysisOptions options, CancellationToken cancellationToken)
        where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentNullException.ThrowIfNull(options);
        AiConfiguration configuration = await configurationSource.GetAsync(cancellationToken);
        List<ProviderConfig> candidates = configuration.Providers
            .Where(p => !options.PrivateSource || p.Provider == AiProvider.Ollama)
            .ToList();
        if (candidates.Count == 0)
        {
            return AnalysisResult.Failure<T>(options.PrivateSource ? AnalysisStatus.PrivateNeedsOllama : AnalysisStatus.NoProviderConfigured);
        }

        long spent = await GetMonthlySpendMicroUsdAsync(cancellationToken);
        AnalysisStatus lastFailure = AnalysisStatus.Failed;
        foreach (ProviderConfig provider in candidates)
        {
            string key = CacheKey(task, provider, configuration.Profile, options.Depth, text, context);
            T? cached = await ReadCacheAsync<T>(key, cancellationToken);
            if (cached is not null)
            {
                return new AnalysisResult<T>(AnalysisStatus.Success, cached, provider, FromCache: true);
            }

            ModelPrice? price = configuration.Prices.GetValueOrDefault(provider.Model);
            if (IsOverBudget(provider, price, spent, configuration.MonthlyLimitMicroUsd))
            {
                lastFailure = AnalysisStatus.BudgetExceeded;
                continue;
            }

            if (!await clientFactory.IsReachableAsync(provider, cancellationToken))
            {
                lastFailure = AnalysisStatus.ProviderUnreachable;
                continue;
            }

            try
            {
                (T value, UsageDetails? usage) = await CallAsync<T>(provider, task, text, context, configuration.Profile, options.Depth, cancellationToken);
                await StoreAsync(key, provider, value, usage, price, cancellationToken);
                return new AnalysisResult<T>(AnalysisStatus.Success, value, provider, FromCache: false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Any provider error (network, quota, refusal, bad output) moves on to the next provider in the list.
                LogProviderFailed(provider.Provider, provider.Model, exception);
                lastFailure = AnalysisStatus.Failed;
            }
        }

        return AnalysisResult.Failure<T>(lastFailure);
    }

    private async Task<(T Value, UsageDetails? Usage)> CallAsync<T>(
        ProviderConfig provider,
        AnalysisTask task,
        string text,
        string? context,
        LearnerProfile profile,
        ExplanationDepth depth,
        CancellationToken cancellationToken)
        where T : class
    {
        ProviderClient client = clientFactory.Create(provider);
        List<ChatMessage> messages =
        [
            client.SystemMessage,
            new(ChatRole.User, Prompts.BuildRequest(task, text, context, profile, depth)),
        ];

        UsageDetails? usage = null;
        for (int attempt = 1; attempt <= ParseAttempts; attempt++)
        {
            ChatResponse<T> response = await client.Client.GetResponseAsync<T>(
                messages,
                SerializerOptions,
                client.Options,
                useJsonSchemaResponseFormat: true,
                cancellationToken);
            usage = Add(usage, response.Usage);
            if (response.TryGetResult(out T? value) && value is not null)
            {
                return (value, usage);
            }
        }

        throw new InvalidDataException($"The {provider.Provider} model returned output that does not match the {typeof(T).Name} schema.");
    }

    private async Task<T?> ReadCacheAsync<T>(string key, CancellationToken cancellationToken)
        where T : class
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        string? json = await db.AiResults.Where(r => r.CacheKey == key).Select(r => r.ResultJson).SingleOrDefaultAsync(cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<T>(json, SerializerOptions);
    }

    private async Task StoreAsync<T>(string key, ProviderConfig provider, T value, UsageDetails? usage, ModelPrice? price, CancellationToken cancellationToken)
    {
        DateTimeOffset now = clock.GetUtcNow();
        UsageCounts counts = ToCounts(usage);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        db.AiResults.Add(new AiResult
        {
            CacheKey = key,
            Provider = provider.Provider,
            Model = provider.Model,
            PromptVersion = Prompts.Version,
            ResultJson = JsonSerializer.Serialize(value, SerializerOptions),
            CreatedAt = now,
        });
        db.AiUsage.Add(new AiUsageRecord
        {
            Provider = provider.Provider,
            Model = provider.Model,
            InputTokens = counts.InputTokens,
            CachedInputTokens = counts.CachedInputTokens,
            OutputTokens = counts.OutputTokens,
            CostMicroUsd = price is null ? 0 : Pricing.CostMicroUsd(counts, price),
            PriceKnown = price is not null || provider.Provider == AiProvider.Ollama,
            CreatedAt = now,
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsOverBudget(ProviderConfig provider, ModelPrice? price, long spent, long? limit) =>
        limit is long max
        && provider.Provider != AiProvider.Ollama
        && price is not null
        && spent >= max;

    private DateTimeOffset CurrentMonthStart()
    {
        DateTimeOffset local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), clock.LocalTimeZone);
        DateTime firstDay = new(local.Year, local.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(firstDay, clock.LocalTimeZone.GetUtcOffset(firstDay));
    }

    private static UsageCounts ToCounts(UsageDetails? usage)
    {
        long cacheWrite = usage?.AdditionalCounts is { } extra && extra.TryGetValue(CacheCreationCount, out long written) ? written : 0;
        return new UsageCounts(
            usage?.InputTokenCount ?? 0,
            usage?.CachedInputTokenCount ?? 0,
            cacheWrite,
            usage?.OutputTokenCount ?? 0);
    }

    private static UsageDetails? Add(UsageDetails? total, UsageDetails? next)
    {
        if (next is null)
        {
            return total;
        }

        if (total is null)
        {
            return next;
        }

        total.Add(next);
        return total;
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        JsonSerializerOptions options = new(AIJsonUtilities.DefaultOptions);
        options.Converters.Add(new JsonStringEnumConverter());
        options.MakeReadOnly();
        return options;
    }

    // Key the Anthropic adapter uses in UsageDetails.AdditionalCounts for prompt-cache writes.
    private const string CacheCreationCount = "CacheCreationInputTokens";

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI provider {Provider} ({Model}) failed; trying the next provider.")]
    private partial void LogProviderFailed(AiProvider provider, string model, Exception exception);
}