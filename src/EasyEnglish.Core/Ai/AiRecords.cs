namespace EasyEnglish.Core.Ai;

public sealed class AiResult
{
    public const int CacheKeyLength = 64;
    public const int ModelMaxLength = 200;

    public required string CacheKey { get; set; }

    public AiProvider Provider { get; set; }

    public required string Model { get; set; }

    public int PromptVersion { get; set; }

    public required string ResultJson { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class AiUsageRecord
{
    public long Id { get; set; }

    public AiProvider Provider { get; set; }

    public required string Model { get; set; }

    public long InputTokens { get; set; }

    public long CachedInputTokens { get; set; }

    public long OutputTokens { get; set; }

    public long CostMicroUsd { get; set; }

    public bool PriceKnown { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}