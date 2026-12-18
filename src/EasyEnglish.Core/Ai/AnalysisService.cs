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
public sealed record MonthlySpend(long MicroUsd, bool IncludesUnknownPrices)
{
    // D16, D92: a warning from this share of the limit, before AI pauses at the limit itself.
    public bool IsNearLimit(long? limitMicroUsd) =>
        limitMicroUsd is long limit && MicroUsd >= limit * Pricing.LimitWarningShare && MicroUsd < limit;
}

// NearMonthlyLimit: this answer brought the month's spending close to the limit (D92).
public sealed record AnalysisResult<T>(AnalysisStatus Status, T? Value, ProviderConfig? Provider, bool FromCache, bool NearMonthlyLimit = false)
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

    public static JsonSerializerOptions SerializerOptions { get; } = CreateSerializerOptions();

    public Task<AnalysisResult<WordInContext>> ExplainWordAsync(string word, string sentence, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<WordInContext>(AnalysisTask.ExplainWord, word, sentence, options, cancellationToken);

    public Task<AnalysisResult<SentenceAnalysis>> AnalyzeSentenceAsync(string sentence, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<SentenceAnalysis>(AnalysisTask.AnalyzeSentence, sentence, null, options, cancellationToken);

    public Task<AnalysisResult<ParagraphTranslation>> TranslateParagraphAsync(string text, AnalysisOptions options, CancellationToken cancellationToken = default) =>
        RunAsync<ParagraphTranslation>(AnalysisTask.TranslateParagraph, text, null, options, cancellationToken);

    // D22, D119: any item can ask for a hook in a chosen style; the hook it has now is passed so the new one differs.
    public Task<AnalysisResult<MemoryHook>> CreateMemoryHookAsync(MemoryHookRequest request, AnalysisOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        string context = Prompts.MemoryHookContext(request.Kind, request.Meaning, request.PreviousHook, request.Style);
        return RunAsync<MemoryHook>(AnalysisTask.MemoryHook, request.Term, context, options, cancellationToken);
    }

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

    // D119: each press of "Mẹo nhớ mới" asks for a new hook; a cached one would repeat the hook just turned down.
    private static bool IsCached(AnalysisTask task) => task != AnalysisTask.MemoryHook;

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
            T? cached = IsCached(task) ? await ReadCacheAsync<T>(key, cancellationToken) : null;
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
            IReadOnlyList<BilledUsage> billed;
            try
            {
                (value, billed) = await CallAsync<T>(provider, task, text, context, configuration.Profile, options.Depth, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Any provider error (network, quota, refusal, bad output) moves on to the next provider in the list.
                LogProviderFailed(provider.Provider, provider.Model, exception);
                lastFailure = AnalysisStatus.Failed;
                continue;
            }

            // The answer is paid for: record its cost and keep it even if the request was cancelled meanwhile.
            await RecordUsageAsync(provider, billed, configuration.Prices);
            if (IsCached(task))
            {
                await CacheAsync(key, provider, value);
            }

            bool nearLimit = (await GetMonthlySpendAsync(CancellationToken.None)).IsNearLimit(configuration.MonthlyLimitMicroUsd);
            return new AnalysisResult<T>(AnalysisStatus.Success, value, provider, FromCache: false, nearLimit);
        }

        return AnalysisResult.Failure<T>(lastFailure);
    }

    private async Task<(T Value, IReadOnlyList<BilledUsage> Billed)> CallAsync<T>(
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

        List<BilledUsage> billed = [];
        for (int attempt = 1; attempt <= ParseAttempts; attempt++)
        {
            ChatResponse<T> response = await client.Client.GetResponseAsync<T>(
                messages,
                SerializerOptions,
                client.Options,
                useJsonSchemaResponseFormat: true,
                cancellationToken);
            billed.AddRange(BilledUsages.From(response, provider.Model));
            if (response.TryGetResult(out T? value) && value is not null)
            {
                return (value, billed);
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

    // One row per model that ran, each priced at its own rate (D94).
    private async Task RecordUsageAsync(ProviderConfig provider, IEnumerable<BilledUsage> billed, IReadOnlyDictionary<string, ModelPrice> prices)
    {
        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(CancellationToken.None);
        foreach (BilledUsage usage in BilledUsages.ByModel(billed))
        {
            ModelPrice? price = prices.GetValueOrDefault(usage.Model);
            db.AiUsage.Add(new AiUsageRecord
            {
                Provider = provider.Provider,
                Model = usage.Model,
                InputTokens = usage.Counts.InputTokens,
                CachedInputTokens = usage.Counts.CachedInputTokens,
                OutputTokens = usage.Counts.OutputTokens,
                CostMicroUsd = price is null ? 0 : Pricing.CostMicroUsd(usage.Counts, price),
                PriceKnown = price is not null || !provider.Provider.IsBilledPerToken(),
                CreatedAt = now,
            });
        }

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