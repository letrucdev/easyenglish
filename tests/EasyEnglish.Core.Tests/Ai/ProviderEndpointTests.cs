using EasyEnglish.Core.Ai;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class ProviderEndpointTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void Parse_Empty_IsNone(string? text)
    {
        Assert.AreEqual(EndpointCheck.None, ProviderEndpoint.Parse(text, out Uri? endpoint));
        Assert.IsNull(endpoint);
    }

    [TestMethod]
    [DataRow("https://api.groq.com/openai/v1")]
    [DataRow(" https://openrouter.ai/api/v1 ")]
    [DataRow("http://localhost:1234/v1")]
    [DataRow("http://127.0.0.1:11434")]
    public void Parse_HttpsOrLocalHttp_IsValid(string text)
    {
        Assert.AreEqual(EndpointCheck.Valid, ProviderEndpoint.Parse(text, out Uri? endpoint));
        Assert.IsNotNull(endpoint);
    }

    [TestMethod]
    public void Parse_HttpToAnotherMachine_NeedsHttps()
    {
        Assert.AreEqual(EndpointCheck.NeedsHttps, ProviderEndpoint.Parse("http://192.168.1.20:11434", out Uri? endpoint));
        Assert.IsNull(endpoint);
    }

    [TestMethod]
    [DataRow("api.openai.com")]
    [DataRow("htps//typo")]
    [DataRow("ftp://example.com")]
    public void Parse_NotAWebAddress_IsInvalid(string text)
    {
        Assert.AreEqual(EndpointCheck.Invalid, ProviderEndpoint.Parse(text, out Uri? endpoint));
        Assert.IsNull(endpoint);
    }

    [TestMethod]
    [DataRow("http://api.groq.com/openai/v1")]
    [DataRow("api.groq.com/openai/v1")]
    public void TryGetUsable_EndpointThatFailsTheCheck_IsFalse(string text)
    {
        Assert.IsFalse(ProviderEndpoint.TryGetUsable(text, out Uri? endpoint));
        Assert.IsNull(endpoint);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("https://api.groq.com/openai/v1")]
    public void TryGetUsable_NoneOrValid_IsTrue(string? text)
    {
        Assert.IsTrue(ProviderEndpoint.TryGetUsable(text, out _));
    }

    [TestMethod]
    public void TryCreate_RowWithEndpointNeedingHttps_IsLeftOut()
    {
        Assert.IsNull(ProviderConfig.TryCreate("row", AiProvider.OpenAiCompatible, "llama-3.3-70b", "http://api.groq.com/openai/v1"));
    }

    [TestMethod]
    [DataRow(null, "gpt-5-mini")]
    [DataRow("row", "")]
    [DataRow("row", "   ")]
    public void TryCreate_RowWithoutIdOrModel_IsLeftOut(string? id, string model)
    {
        Assert.IsNull(ProviderConfig.TryCreate(id, AiProvider.OpenAiCompatible, model, null));
    }

    [TestMethod]
    public void TryCreate_ValidRow_KeepsEndpointAndTrimsModel()
    {
        ProviderConfig? config = ProviderConfig.TryCreate("row", AiProvider.OpenAiCompatible, " gpt-5-mini ", "https://api.openai.com/v1");

        Assert.IsNotNull(config);
        Assert.AreEqual("gpt-5-mini", config.Model);
        Assert.AreEqual(new Uri("https://api.openai.com/v1"), config.Endpoint);
    }

    [TestMethod]
    public void TryCreate_EndpointLeftFromAnotherVendor_IsIgnoredWhereTheVendorTakesNone()
    {
        ProviderConfig? config = ProviderConfig.TryCreate("row", AiProvider.Anthropic, "claude-haiku-5-5", "http://api.groq.com/openai/v1");

        Assert.IsNotNull(config);
        Assert.IsNull(config.Endpoint);
    }
}