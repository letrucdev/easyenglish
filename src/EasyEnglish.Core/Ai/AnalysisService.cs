using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Reminders;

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

// IncludesUnknownPrices: some paid calls this month used a model with no known price, so they count as 0 (D72).
public sealed record MonthlySpend(long MicroUsd, bool IncludesUnknownPrices);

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
    private const char CacheKeySeparator = '\u001F';

    // Key the Anthropic adapter uses in UsageDetails.AdditionalCounts for prompt-cache writes.
    private const string CacheCreationCount = "CacheCreationInputTokens";

    public static JsonSerializerOptions SerializerOptions { get; } = CreateSerializerOptions();

    public Task<AnalysisResult<WordInContext>> ExplainWordAsync(string word, string sentence, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<WordInContext>(AnalysisTask.ExplainWord, word, sentence, options, cancellationToken);

    public Task<AnalysisResult<SentenceAnalysis>> AnalyzeSentenceAsync(string sentence, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<SentenceAnalysis>(AnalysisTask.AnalyzeSentence, sentence, null, options, cancellationToken);

    public Task<AnalysisResult<ParagraphTranslation>> TranslateParagraphAsync(string text, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<ParagraphTranslation>(AnalysisTask.TranslateParagraph, text, null, options, cancellationToken);

    // Decision D22: an often-forgotten item gets a hook from a new angle; the previous hook is passed as context.
    public Task<AnalysisResult<MemoryHook>> CreateMemoryHookAsync(string term, string meaning, string? previousHook, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<MemoryHook>(AnalysisTask.MemoryHook, term, Prompts.MemoryHookContext(meaning, previousHook), options, cancellationToken);

    public async Task<MonthlySpend> GetMonthlySpendAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset monthStart = CurrentMonthStart();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        IQueryable<AiUsageRecord> thisMonth = db.AiUsage.Where(u => u.CreatedAt >= monthStart);
        long spent = await thisMonth.SumAsync(u => u.CostMicroUsd, cancellationToken);
        bool unknown = await thisMonth.AnyAsync(u => !u.PriceKnown, cancellationToken);
        return new MonthlySpend(spent, unknown);
    }

    public async Task ClearCacheAsync(CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.AiResults.ExecuteDeleteAsync(cancellationToken);
    }

    internal static string CacheKey(AnalysisTask task, ProviderConfig provider, LearnerProfile profile, ExplanationDepth depth, string text, string? context)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(profile);
        string material = string.Join(
            CacheKeySeparator,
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
            .Where(p => !options.PrivateSource || p.KeepsTextOnDevice)
            .ToList();
        if (candidates.Count == 0)
        {
            return AnalysisResult.Failure<T>(options.PrivateSource ? AnalysisStatus.PrivateNeedsOllama : AnalysisStatus.NoProviderConfigured);
        }

        long spent = (await GetMonthlySpendAsync(cancellationToken)).MicroUsd;
        AnalysisStatus lastFailure = AnalysisStatus.Failed;
        foreach (ProviderConfig provider in candidates)
        {
            string key = CacheKey(task, provider, configuration.Profile, options.Depth, text, context);
            T? cached = await ReadCacheAsync<T>(key, cancellationToken);
            if (cached is not null)
            {
                return new AnalysisResult<T>(AnalysisStatus.Success, cached, provider, FromCache: true);
            }

            if (IsOverBudget(provider, spent, configuration.MonthlyLimitMicroUsd))
            {
                lastFailure = AnalysisStatus.BudgetExceeded;
                continue;
            }

            if (!await clientFactory.IsReachableAsync(provider, cancellationToken))
            {
                lastFailure = AnalysisStatus.ProviderUnreachable;
                continue;
            }

            T value;
            UsageDetails? usage;
            try
            {
                (value, usage) = await CallAsync<T>(provider, task, text, context, configuration.Profile, options.Depth, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Any provider error (network, quota, refusal, bad output) moves on to the next provider in the list.
                LogProviderFailed(provider.Provider, provider.Model, exception);
                lastFailure = AnalysisStatus.Failed;
                continue;
            }

            // The answer is paid for: record its cost and keep it even if the request was cancelled meanwhile.
            await RecordUsageAsync(provider, usage, configuration.Prices.GetValueOrDefault(provider.Model));
            await CacheAsync(key, provider, value);
            return new AnalysisResult<T>(AnalysisStatus.Success, value, provider, FromCache: false);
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
        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, SerializerOptions);
        }
        catch (JsonException exception)
        {
            // An unreadable result (for example written by an older shape) is dropped so the provider is asked again.
            LogCacheUnreadable(exception);
            await db.AiResults.Where(r => r.CacheKey == key).ExecuteDeleteAsync(cancellationToken);
            return null;
        }
    }

    private async Task RecordUsageAsync(ProviderConfig provider, UsageDetails? usage, ModelPrice? price)
    {
        UsageCounts counts = ToCounts(usage);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(CancellationToken.None);
        db.AiUsage.Add(new AiUsageRecord
        {
            Provider = provider.Provider,
            Model = provider.Model,
            InputTokens = counts.InputTokens,
            CachedInputTokens = counts.CachedInputTokens,
            OutputTokens = counts.OutputTokens,
            CostMicroUsd = price is null ? 0 : Pricing.CostMicroUsd(counts, price),
            PriceKnown = price is not null || !provider.Provider.IsBilledPerToken(),
            CreatedAt = clock.GetUtcNow(),
        });
        await db.SaveChangesAsync(CancellationToken.None);
    }

    private async Task CacheAsync<T>(string key, ProviderConfig provider, T value)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(CancellationToken.None);
        db.AiResults.Add(new AiResult
        {
            CacheKey = key,
            Provider = provider.Provider,
            Model = provider.Model,
            PromptVersion = Prompts.Version,
            ResultJson = JsonSerializer.Serialize(value, SerializerOptions),
            CreatedAt = clock.GetUtcNow(),
        });
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException exception) when (SqliteErrors.IsPrimaryKeyViolation(exception))
        {
            // The same request finished twice at once; the first stored result stays.
            LogCacheWriteSkipped(exception);
        }
        catch (DbUpdateException exception)
        {
            // The answer was paid for and is still shown; only the next identical request asks again.
            LogCacheWriteFailed(exception);
        }
    }

    // D16, D72: above the limit every paid model pauses, also one whose price is unknown.
    private static bool IsOverBudget(ProviderConfig provider, long spent, long? limit) =>
        limit is long max && provider.Provider.IsBilledPerToken() && spent >= max;

    private DateTimeOffset CurrentMonthStart()
    {
        DateOnly today = LocalCalendar.LocalDate(clock.GetUtcNow(), clock.LocalTimeZone);
        return LocalCalendar.ToInstant(new DateOnly(today.Year, today.Month, 1), TimeOnly.MinValue, clock.LocalTimeZone);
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI provider {Provider} ({Model}) failed; trying the next provider.")]
    private partial void LogProviderFailed(AiProvider provider, string model, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A cached AI result could not be read and was removed.")]
    private partial void LogCacheUnreadable(Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "An AI result was already cached by a parallel request.")]
    private partial void LogCacheWriteSkipped(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "An AI result could not be cached.")]
    private partial void LogCacheWriteFailed(Exception exception);
}