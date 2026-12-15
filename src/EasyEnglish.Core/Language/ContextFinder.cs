using System.Text.RegularExpressions;

namespace EasyEnglish.Core.Language;

public static partial class ContextFinder
{
    // Returns the sentence of the paragraph that contains the selection, or null when it cannot be found.
    public static string? SentenceContaining(string? paragraph, string selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (string.IsNullOrWhiteSpace(paragraph) || string.IsNullOrWhiteSpace(selection))
        {
            return null;
        }

        string flat = Whitespace().Replace(paragraph, " ").Trim();
        string needle = Whitespace().Replace(selection, " ").Trim();
        return SentenceSplitter.Split(flat).FirstOrDefault(sentence => sentence.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}