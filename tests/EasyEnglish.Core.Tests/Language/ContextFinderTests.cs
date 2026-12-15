using EasyEnglish.Core.Language;

namespace EasyEnglish.Core.Tests.Language;

[TestClass]
public sealed class ContextFinderTests
{
    private const string Paragraph = "Small businesses adapt quickly. They tend to be more resilient\nduring a crisis. Owners agree.";

    [TestMethod]
    public void SentenceContaining_WordInSecondSentence_ReturnsThatSentence()
    {
        string? sentence = ContextFinder.SentenceContaining(Paragraph, "resilient");

        Assert.AreEqual("They tend to be more resilient during a crisis.", sentence);
    }

    [TestMethod]
    public void SentenceContaining_DifferentCase_StillMatches()
    {
        string? sentence = ContextFinder.SentenceContaining(Paragraph, "OWNERS");

        Assert.AreEqual("Owners agree.", sentence);
    }

    [TestMethod]
    public void SentenceContaining_SelectionNotInParagraph_ReturnsNull()
    {
        Assert.IsNull(ContextFinder.SentenceContaining(Paragraph, "meticulous"));
    }

    [TestMethod]
    public void SentenceContaining_NoParagraph_ReturnsNull()
    {
        Assert.IsNull(ContextFinder.SentenceContaining(null, "resilient"));
    }
}