using System.Text.RegularExpressions;

namespace EasyEnglish.Core.Language;

public static partial class SentenceSplitter
{
    // Abbreviations whose trailing period does not end a sentence.
    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "mr", "mrs", "ms", "dr", "prof", "sr", "jr", "st", "vs", "etc", "e.g", "i.e", "inc", "ltd", "co", "no", "fig", "approx", "dept", "u.s", "u.k",
    };

    public static IReadOnlyList<string> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<string> sentences = [];
        int start = 0;
        foreach (Match boundary in Boundary().Matches(text))
        {
            int end = boundary.Index + boundary.Length;
            string candidate = text[start..end].Trim();
            if (EndsWithAbbreviation(candidate))
            {
                continue;
            }

            if (candidate.Length > 0)
            {
                sentences.Add(candidate);
            }

            start = end;
        }

        string rest = text[start..].Trim();
        if (rest.Length > 0)
        {
            sentences.Add(rest);
        }

        return sentences;
    }

    private static bool EndsWithAbbreviation(string candidate)
    {
        if (!candidate.EndsWith('.'))
        {
            return false;
        }

        Match last = LastWord().Match(candidate);
        return last.Success && (Abbreviations.Contains(last.Groups["word"].Value) || last.Groups["word"].Value.Length == 1);
    }

    // Sentence-ending punctuation (with closing quotes) followed by whitespace and an upper-case letter, digit or quote.
    [GeneratedRegex(@"[.!?]+[""'”’)]*(?=\s+[\p{Lu}\p{N}""'“‘(])")]
    private static partial Regex Boundary();

    [GeneratedRegex(@"(?<word>[\p{L}.]+?)\.$")]
    private static partial Regex LastWord();
}