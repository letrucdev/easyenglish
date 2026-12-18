using EasyEnglish.Core.Ai;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class ApiKeyFilesTests
{
    [TestMethod]
    public void For_SameRowOtherVendor_GivesAnotherFile()
    {
        Assert.AreNotEqual(ApiKeyFiles.For("a1", AiProvider.OpenAiCompatible), ApiKeyFiles.For("a1", AiProvider.Gemini));
    }

    [TestMethod]
    public void LegacyMoves_TwoRowsOfOneVendor_MovesToTheFirstOnly()
    {
        IReadOnlyList<(string From, string To)> moves = ApiKeyFiles.LegacyMoves(
            [("first", AiProvider.OpenAiCompatible), ("second", AiProvider.OpenAiCompatible), ("claude", AiProvider.Anthropic)]);

        Assert.HasCount(2, moves);
        Assert.Contains((ApiKeyFiles.Legacy(AiProvider.OpenAiCompatible), ApiKeyFiles.For("first", AiProvider.OpenAiCompatible)), moves);
        Assert.Contains((ApiKeyFiles.Legacy(AiProvider.Anthropic), ApiKeyFiles.For("claude", AiProvider.Anthropic)), moves);
    }

    [TestMethod]
    public void Orphans_FileOfARemovedRow_IsListed()
    {
        string kept = ApiKeyFiles.For("kept", AiProvider.Anthropic);
        string keptOtherVendor = ApiKeyFiles.For("kept", AiProvider.Gemini);
        string removed = ApiKeyFiles.For("removed", AiProvider.OpenAiCompatible);
        string legacy = ApiKeyFiles.Legacy(AiProvider.Gemini);

        IReadOnlyList<string> orphans = ApiKeyFiles.Orphans([kept, keptOtherVendor, removed, legacy, "notes.txt"], ["kept"]);

        CollectionAssert.AreEqual(new[] { removed }, orphans.ToArray());
    }
}
