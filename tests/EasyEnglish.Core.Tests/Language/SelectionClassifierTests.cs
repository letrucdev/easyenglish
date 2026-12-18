using EasyEnglish.Core.Language;

namespace EasyEnglish.Core.Tests.Language;

[TestClass]
public sealed class SelectionClassifierTests
{
    private static readonly string[] ThreeSentences =
        ["Thanks for the notes.", "If I had known, I would have prepared earlier.", "Next time, could you add me?"];

    [TestMethod]
    [DataRow("resilient", SelectionKind.Word, "resilient", DisplayName = "Single word")]
    [DataRow("  resilient, ", SelectionKind.Word, "resilient", DisplayName = "Word with surrounding punctuation")]
    [DataRow("don't", SelectionKind.Word, "don't", DisplayName = "Contraction is one word")]
    [DataRow("well-known", SelectionKind.Word, "well-known", DisplayName = "Hyphenated compound is one word")]
    [DataRow("took off", SelectionKind.Phrase, "took off", DisplayName = "Two-word phrasal verb")]
    [DataRow("look forward to", SelectionKind.Phrase, "look forward to", DisplayName = "Three-word phrase")]
    [DataRow("a b c d e", SelectionKind.Phrase, "a b c d e", DisplayName = "Five words without final punctuation is a phrase")]
    [DataRow("one two three four five six", SelectionKind.Sentence, "one two three four five six", DisplayName = "Six words is a sentence")]
    [DataRow("She left.", SelectionKind.Sentence, "She left.", DisplayName = "Short text ending with a period is a sentence")]
    [DataRow("If I had known about the meeting, I would have prepared earlier.", SelectionKind.Sentence, "If I had known about the meeting, I would have prepared earlier.", DisplayName = "Conditional sentence")]
    public void Classify_Selection_ReturnsKindAndText(string selection, SelectionKind expectedKind, string expectedText)
    {
        ClassifiedSelection result = SelectionClassifier.Classify(selection);

        Assert.AreEqual(expectedKind, result.Kind);
        Assert.AreEqual(expectedText, result.Text);
    }

    [TestMethod]
    [DataRow("", DisplayName = "Empty string")]
    [DataRow("   ", DisplayName = "Whitespace only")]
    [DataRow("123 - 456", DisplayName = "No letters")]
    [DataRow(null, DisplayName = "Null")]
    public void Classify_NoLetters_ReturnsEmpty(string? selection)
    {
        ClassifiedSelection result = SelectionClassifier.Classify(selection);

        Assert.AreEqual(SelectionKind.Empty, result.Kind);
        Assert.IsEmpty(result.Sentences);
    }

    [TestMethod]
    public void Classify_SeveralSentences_ReturnsParagraphWithEachSentence()
    {
        const string Text = "Thanks for the notes. If I had known, I would have prepared earlier. Next time, could you add me?";

        ClassifiedSelection result = SelectionClassifier.Classify(Text);

        Assert.AreEqual(SelectionKind.Paragraph, result.Kind);
        CollectionAssert.AreEqual(ThreeSentences, result.Sentences.ToArray());
    }

    [TestMethod]
    public void Classify_LineBreaksInsideSentence_CollapsesToOneSentence()
    {
        ClassifiedSelection result = SelectionClassifier.Classify("If I had known about\nthe meeting, I would have prepared.");

        Assert.AreEqual(SelectionKind.Sentence, result.Kind);
        Assert.AreEqual("If I had known about the meeting, I would have prepared.", result.Text);
    }
}

[TestClass]
public sealed class SentenceSplitterTests
{
    [TestMethod]
    [DataRow("Mr. Smith arrived. He sat down.", new[] { "Mr. Smith arrived.", "He sat down." }, DisplayName = "Title abbreviation")]
    [DataRow("Bring tools, e.g. a hammer. Then start.", new[] { "Bring tools, e.g. a hammer.", "Then start." }, DisplayName = "e.g. abbreviation")]
    [DataRow("He works in the U.S. Now he is happy.", new[] { "He works in the U.S. Now he is happy." }, DisplayName = "Country abbreviation keeps one sentence")]
    [DataRow("Really? Yes! \"Great.\" Done.", new[] { "Really?", "Yes!", "\"Great.\"", "Done." }, DisplayName = "Question, exclamation and quoted sentence")]
    [DataRow("version 2.5 is out. It works.", new[] { "version 2.5 is out.", "It works." }, DisplayName = "Decimal number is not a boundary")]
    [DataRow("no final punctuation", new[] { "no final punctuation" }, DisplayName = "Single fragment")]
    public void Split_Text_ReturnsSentences(string text, string[] expected)
    {
        IReadOnlyList<string> sentences = SentenceSplitter.Split(text);

        CollectionAssert.AreEqual(expected, sentences.ToArray());
    }
}