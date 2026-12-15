using EasyEnglish.Core.Ai;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class PricingTests
{
    private static readonly ModelPrice Opus = Pricing.Defaults["claude-opus-5-5"];

    [TestMethod]
    public void CostMicroUsd_UncachedAndCachedInput_PricesEachPartSeparately()
    {
        UsageCounts usage = new(InputTokens: 1000, CachedInputTokens: 600, CacheWriteTokens: 0, OutputTokens: 500);

        long cost = Pricing.CostMicroUsd(usage, Opus);

        // 400 x $4 + 600 x $0.20 + 500 x $20 per million tokens = 1600 + 120 + 10000 micro-dollars.
        Assert.AreEqual(11_720, cost);
    }

    [TestMethod]
    public void CostMicroUsd_CacheWrite_UsesCacheWritePrice()
    {
        UsageCounts usage = new(InputTokens: 2000, CachedInputTokens: 0, CacheWriteTokens: 2000, OutputTokens: 0);

        long cost = Pricing.CostMicroUsd(usage, Opus);

        Assert.AreEqual(10_000, cost);
    }

    [TestMethod]
    public void CostMicroUsd_NoTokens_IsZero()
    {
        long cost = Pricing.CostMicroUsd(new UsageCounts(0, 0, 0, 0), Opus);

        Assert.AreEqual(0, cost);
    }

    [TestMethod]
    public void CostMicroUsd_FractionOfMicroDollar_RoundsHalfAwayFromZero()
    {
        ModelPrice haiku = Pricing.Defaults["claude-haiku-5-5"];

        long cost = Pricing.CostMicroUsd(new UsageCounts(InputTokens: 5, CachedInputTokens: 0, CacheWriteTokens: 0, OutputTokens: 0), haiku);

        // 5 x $0.10 per million = 0.5 micro-dollars, rounded up to 1.
        Assert.AreEqual(1, cost);
    }
}