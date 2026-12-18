using Anthropic.Models.Beta.Messages;

using Microsoft.Extensions.AI;

namespace EasyEnglish.Core.Ai;

// One billed attempt of a call: the model that ran it and its tokens (D94).
public sealed record BilledUsage(string Model, UsageCounts Counts);

public static class BilledUsages
{
    // The name Microsoft.Extensions.AI gives Anthropic's cache-write tokens in UsageDetails.AdditionalCounts.
    private const string CacheCreationCount = "CacheCreationInputTokens";

    // A Claude call served by a fallback lists each attempt in usage.iterations, billed at the model that ran it; the
    // top-level usage covers only the last one: https://platform.claude.com/docs/en/build-with-claude/refusals-and-fallback
    // Other providers report one attempt, priced at the configured model (their ids in replies carry dated suffixes).
    public static IReadOnlyList<BilledUsage> From(ChatResponse response, string configuredModel)
    {
        ArgumentNullException.ThrowIfNull(response);
        if (response.RawRepresentation is BetaMessage { Usage.Iterations: { Count: > 0 } iterations })
        {
            return iterations
                .Select(i => new BilledUsage(
                    i.Model?.Raw() ?? configuredModel,
                    new UsageCounts(i.InputTokens + i.CacheReadInputTokens + i.CacheCreationInputTokens, i.CacheReadInputTokens, i.CacheCreationInputTokens, i.OutputTokens)))
                .ToList();
        }

        return [new BilledUsage(configuredModel, ToCounts(response.Usage))];
    }

    // Parse retries and fallbacks can bill the same model several times; each model gets one usage row.
    public static IReadOnlyList<BilledUsage> ByModel(IEnumerable<BilledUsage> usages) =>
        usages
            .GroupBy(u => u.Model, StringComparer.Ordinal)
            .Select(g => new BilledUsage(g.Key, new UsageCounts(
                g.Sum(u => u.Counts.InputTokens),
                g.Sum(u => u.Counts.CachedInputTokens),
                g.Sum(u => u.Counts.CacheWriteTokens),
                g.Sum(u => u.Counts.OutputTokens))))
            .ToList();

    // Input counts include cached and cache-write tokens, as the Anthropic adapter and the OpenAI API report them.
    private static UsageCounts ToCounts(UsageDetails? usage)
    {
        long cacheWrite = usage?.AdditionalCounts is { } extra && extra.TryGetValue(CacheCreationCount, out long written) ? written : 0;
        return new UsageCounts(
            usage?.InputTokenCount ?? 0,
            usage?.CachedInputTokenCount ?? 0,
            cacheWrite,
            usage?.OutputTokenCount ?? 0);
    }
}