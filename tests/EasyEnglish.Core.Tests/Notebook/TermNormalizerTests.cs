using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Tests.Notebook;

[TestClass]
public sealed class TermNormalizerTests
{
    [TestMethod]
    [DataRow("Resilient", "resilient", DisplayName = "Upper case is lowered")]
    [DataRow("  take   off \t", "take off", DisplayName = "Whitespace is trimmed and collapsed")]
    [DataRow("don’t", "don't", DisplayName = "Curly apostrophe becomes straight")]
    [DataRow("“Hello”", "\"hello\"", DisplayName = "Curly double quotes become straight")]
    [DataRow("Line one\nline two", "line one line two", DisplayName = "Line breaks become spaces")]
    public void Normalize_Variant_ReturnsCanonicalForm(string input, string expected)
    {
        string actual = TermNormalizer.Normalize(input);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void Normalize_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => TermNormalizer.Normalize(null!));
    }
}