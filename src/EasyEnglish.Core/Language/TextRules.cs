using System.Text.RegularExpressions;

namespace EasyEnglish.Core.Language;

// What a word is and how text is cleaned, shared so the classifier, the dictionary and the notebook agree.
public static partial class TextRules
{
    // Punctuation and quotes around a selected word or phrase.
    public static readonly char[] WordEdgePunctuation = ['.', ',', ';', ':', '!', '?', '"', '\'', '(', ')', '[', ']', '“', '”', '‘', '’', '-'];

    public static string CollapseWhitespace(string text) => Whitespace().Replace(text, " ").Trim();

    public static IReadOnlyList<string> Words(string text) => WordToken().Matches(text).Select(m => m.Value).ToList();

    public static int CountWords(string text) => WordToken().Count(text);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    // Letters or digits, joined by an apostrophe or a hyphen inside the word ("don't", "well-known").
    [GeneratedRegex(@"[\p{L}\p{N}]+(?:['’-][\p{L}\p{N}]+)*")]
    private static partial Regex WordToken();
}