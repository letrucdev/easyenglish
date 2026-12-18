using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class ClozeBuilderTests
{
    [TestMethod]
    public void TryBuild_SurfaceFormInSentence_BlanksTheFormMet()
    {
        Cloze? cloze = ClozeBuilder.TryBuild("The plane took off late.", "take off", "took off");

        Assert.IsNotNull(cloze);
        Assert.AreEqual("The plane _____ late.", cloze.Prompt);
        Assert.AreEqual("took off", cloze.Answer);
    }

    [TestMethod]
    public void TryBuild_TermWithDifferentCase_KeepsTheSentenceCasing()
    {
        Cloze? cloze = ClozeBuilder.TryBuild("Resilient teams recover fast.", "resilient", null);

        Assert.IsNotNull(cloze);
        Assert.AreEqual("_____ teams recover fast.", cloze.Prompt);
        Assert.AreEqual("Resilient", cloze.Answer);
    }

    [TestMethod]
    public void TryBuild_TermOnlyInsideAnotherWord_ReturnsNull()
    {
        Assert.IsNull(ClozeBuilder.TryBuild("They were running late.", "run", null));
    }

    [TestMethod]
    public void TryBuild_PhraseSplitByLineBreak_StillMatches()
    {
        Cloze? cloze = ClozeBuilder.TryBuild("I look forward\nto it.", "look forward to", null);

        Assert.IsNotNull(cloze);
        Assert.AreEqual("I _____ it.", cloze.Prompt);
    }
}