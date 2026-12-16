using EasyEnglish.Core.Dictionary;

namespace EasyEnglish.Core.Tests.Dictionary;

[TestClass]
public sealed class DictionaryTextTests
{
    private static readonly string[] ExpectedWords = ["don't", "look", "well-known"];

    [TestMethod]
    [DataRow("studies", "study", DisplayName = "-ies plural")]
    [DataRow("boxes", "box", DisplayName = "-es plural")]
    [DataRow("checks", "check", DisplayName = "-s plural")]
    [DataRow("running", "run", DisplayName = "Doubled consonant before -ing")]
    [DataRow("making", "make", DisplayName = "Dropped e before -ing")]
    [DataRow("stopped", "stop", DisplayName = "Doubled consonant before -ed")]
    [DataRow("happier", "happy", DisplayName = "-ier comparative")]
    public void RegularBaseForms_InflectedWord_ContainsBaseForm(string word, string expected)
    {
        CollectionAssert.Contains(DictionaryText.RegularBaseForms(word).ToArray(), expected);
    }

    [TestMethod]
    [DataRow("glass", DisplayName = "Double s is not a plural")]
    [DataRow("is", DisplayName = "Stem shorter than two letters")]
    public void RegularBaseForms_NotAPlural_DoesNotStripS(string word)
    {
        CollectionAssert.DoesNotContain(DictionaryText.RegularBaseForms(word).ToArray(), word[..^1]);
    }

    [TestMethod]
    public void Words_SentenceWithCurlyApostrophe_ReturnsLowercaseWords()
    {
        CollectionAssert.AreEqual(ExpectedWords, DictionaryText.Words("Don’t look, well-known!").ToArray());
    }
}