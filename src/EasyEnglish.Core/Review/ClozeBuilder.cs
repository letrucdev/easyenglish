using System.Text.RegularExpressions;

namespace EasyEnglish.Core.Review;

public sealed record Cloze(string Prompt, string Answer);

public static class ClozeBuilder
{
    public const string Blank = "_____";

    // A saved sentence is short; a pattern that runs longer is treated as no match rather than holding up the queue.
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    // Blanks the form met in the sentence ("took off"), or the saved term itself; null when neither appears whole.
    public static Cloze? TryBuild(string sentence, string term, string? surfaceForm)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        ArgumentNullException.ThrowIfNull(term);
        foreach (string? candidate in new[] { surfaceForm, term })
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            string pattern = $@"(?<![\p{{L}}\p{{N}}']){Regex.Escape(candidate.Trim()).Replace(@"\ ", @"\s+", StringComparison.Ordinal)}(?![\p{{L}}\p{{N}}])";
            Match match;
            try
            {
                match = Regex.Match(sentence, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
            }
            catch (RegexMatchTimeoutException)
            {
                continue;
            }

            if (match.Success)
            {
                string prompt = string.Concat(sentence.AsSpan(0, match.Index), Blank, sentence.AsSpan(match.Index + match.Length));
                return new Cloze(prompt, match.Value);
            }
        }

        return null;
    }
}