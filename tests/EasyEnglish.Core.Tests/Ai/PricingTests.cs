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

    [TestMethod]
    public void FromUsdPerMillion_EnteredPrices_PriceCachedInputAsInput()
    {
        ModelPrice price = Pricing.FromUsdPerMillion(0.15m, 0.6m);

        Assert.AreEqual(new ModelPrice(Input: 150_000, Output: 600_000, CacheRead: 150_000, CacheWrite: 150_000), price);
    }

    [TestMethod]
    public void ToUsdAndBack_KeepsMicroDollars()
    {
        Assert.AreEqual(12.345678m, Pricing.ToUsd(12_345_678));
        Assert.AreEqual(12_345_678, Pricing.ToMicroUsd(12.345678m));
    }

    [TestMethod]
    [DataRow(7_999L, false)]
    [DataRow(8_000L, true)]
    [DataRow(9_999L, true)]
    [DataRow(10_000L, false)]
    public void IsNearLimit_FromEightyPercentUntilTheLimit(long spent, bool expected)
    {
        Assert.AreEqual(expected, new MonthlySpend(spent, IncludesUnknownPrices: false).IsNearLimit(10_000));
    }

    [TestMethod]
    public void IsNearLimit_NoLimit_IsFalse()
    {
        Assert.IsFalse(new MonthlySpend(1_000_000, IncludesUnknownPrices: false).IsNearLimit(null));
    }

    [TestMethod]
    [DataRow(double.NaN, 0)]
    [DataRow(-5.0, 0)]
    [DataRow(99_999_999_999_999.0, 1_000_000)]
    [DataRow(1e300, 1_000_000)]
    public void FromEntry_AnyTypedNumber_BecomesAnAmountWithoutOverflow(double typed, int expectedUsd)
    {
        decimal usd = Pricing.FromEntry(typed);

        Assert.AreEqual((decimal)expectedUsd, usd);
        Assert.AreEqual(expectedUsd * Pricing.MicroUsdPerUsd, Pricing.ToMicroUsd(usd));
    }
}