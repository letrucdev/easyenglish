namespace EasyEnglish.Core.Language;

public static class ContextFinder
{
    // Null when the selection is not found in the paragraph.
    public static string? SentenceContaining(string? paragraph, string selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (string.IsNullOrWhiteSpace(paragraph) || string.IsNullOrWhiteSpace(selection))
        {
            return null;
        }

        string flat = TextRules.CollapseWhitespace(paragraph);
        string needle = TextRules.CollapseWhitespace(selection);
        return SentenceSplitter.Split(flat).FirstOrDefault(sentence => sentence.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }
}