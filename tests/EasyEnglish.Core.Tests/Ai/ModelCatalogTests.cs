using EasyEnglish.Core.Ai;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class ModelCatalogTests
{
    private static readonly string[] Listed =
        ["gpt-big-pro", "text-embedding-3-small", "gpt-5", "gpt-5-mini", "gpt-5-mini-2026-01-10", "whisper-1", "gpt-4.1-nano", "gpt-image-1"];

    private static readonly string[] Expected = ["gpt-5-mini", "gpt-4.1-nano", "gpt-5", "gpt-big-pro"];

    [TestMethod]
    public void Rank_ProviderList_PutsFastModelsFirstAndDropsNonChatModelsAndSnapshots()
    {
        IReadOnlyList<ModelOption> ranked = ModelCatalog.Rank(Listed);

        CollectionAssert.AreEqual(Expected, ranked.Select(m => m.Id).ToArray());
        Assert.AreEqual(ModelTier.FastAndCheap, ranked[0].Tier);
        Assert.AreEqual(ModelTier.Strongest, ranked[^1].Tier);
    }

    [TestMethod]
    public async Task ListAsync_Anthropic_ReturnsDocumentedModelsWithFastModelFirst()
    {
        IReadOnlyList<ModelOption> models = await new ModelCatalog().ListAsync(AiProvider.Anthropic, apiKey: null, endpoint: null, CancellationToken.None);

        Assert.AreEqual("claude-haiku-5-5", models[0].Id);
        Assert.AreEqual(ModelTier.FastAndCheap, models[0].Tier);
        Assert.IsTrue(models.All(m => Pricing.Defaults.ContainsKey(m.Id)), "Every listed Claude model needs a default price for the monthly limit.");
    }
}