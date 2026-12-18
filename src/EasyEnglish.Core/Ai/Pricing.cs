namespace EasyEnglish.Core.Ai;

// Prices in micro-US-dollars per million tokens; money is stored as integer micro-dollars because SQLite has no decimal type.
public sealed record ModelPrice(long Input, long Output, long CacheRead, long CacheWrite);

public sealed record UsageCounts(long InputTokens, long CachedInputTokens, long CacheWriteTokens, long OutputTokens);

public static class Pricing
{
    public const long MicroUsdPerUsd = 1_000_000;

    // The most a limit or a price per million tokens can be: far above any real one, and well inside a long of micro-USD.
    public const decimal MaxUsd = 1_000_000m;
    public const decimal LimitWarningShare = 0.8m;
    private const decimal TokensPerPriceUnit = 1_000_000m;

    // Anthropic first-party prices from https://platform.claude.com/docs/en/about-claude/pricing (checked 2026-12-16).
    // OpenAI-compatible and Gemini prices are entered per provider row in Settings (D93).
    public static IReadOnlyDictionary<string, ModelPrice> Defaults { get; } = new Dictionary<string, ModelPrice>(StringComparer.Ordinal)
    {
        [ClaudeModelIds.Opus] = new(Input: 4_000_000, Output: 20_000_000, CacheRead: 200_000, CacheWrite: 5_000_000),
        [ClaudeModelIds.Sonnet] = new(Input: 2_000_000, Output: 10_000_000, CacheRead: 100_000, CacheWrite: 2_500_000),
        [ClaudeModelIds.Haiku] = new(Input: 100_000, Output: 500_000, CacheRead: 10_000, CacheWrite: 125_000),
        [ClaudeModelIds.Fable] = new(Input: 8_000_000, Output: 40_000_000, CacheRead: 200_000, CacheWrite: 10_000_000),
    };

    public static long CostMicroUsd(UsageCounts usage, ModelPrice price)
    {
        ArgumentNullException.ThrowIfNull(usage);
        ArgumentNullException.ThrowIfNull(price);
        long uncachedInput = Math.Max(0, usage.InputTokens - usage.CachedInputTokens - usage.CacheWriteTokens);
        decimal total =
            (uncachedInput * (decimal)price.Input)
            + (usage.CachedInputTokens * (decimal)price.CacheRead)
            + (usage.CacheWriteTokens * (decimal)price.CacheWrite)
            + (usage.OutputTokens * (decimal)price.Output);
        return (long)Math.Round(total / TokensPerPriceUnit, MidpointRounding.AwayFromZero);
    }

    public static decimal ToUsd(long microUsd) => microUsd / (decimal)MicroUsdPerUsd;

    public static long ToMicroUsd(decimal usd) => (long)Math.Round(Math.Clamp(usd, 0, MaxUsd) * MicroUsdPerUsd, MidpointRounding.AwayFromZero);

    // A number typed in a box becomes an amount here, never an overflow.
    public static decimal FromEntry(double usd) => double.IsNaN(usd) || usd <= 0 ? 0 : usd >= (double)MaxUsd ? MaxUsd : (decimal)usd;

    // D93: the user enters input and output prices only; cached input is priced as input, so the limit errs on the safe side.
    public static ModelPrice FromUsdPerMillion(decimal input, decimal output)
    {
        long inputPrice = ToMicroUsd(input);
        return new ModelPrice(inputPrice, ToMicroUsd(output), CacheRead: inputPrice, CacheWrite: inputPrice);
    }
}