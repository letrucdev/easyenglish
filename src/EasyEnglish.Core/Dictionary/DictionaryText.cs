using System.Text.RegularExpressions;

using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Dictionary;

// Text rules shared by the dictionary writer and the lookup, so both normalise words the same way.
public static partial class DictionaryText
{
    private const int MinStemLength = 2;

    // Very common function words: their dictionary senses add noise to a sentence's word list.
    private static readonly HashSet<string> FunctionWords = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "and", "or", "but", "if", "so", "as", "than", "that", "this", "these", "those",
        "of", "to", "in", "on", "at", "by", "for", "with", "from", "into", "about", "up", "out",
        "i", "you", "he", "she", "it", "we", "they", "me", "him", "her", "us", "them",
        "my", "your", "his", "its", "our", "their", "mine", "yours",
        "is", "am", "are", "was", "were", "be", "been", "being", "do", "does", "did",
        "have", "has", "had", "will", "would", "can", "could", "shall", "should", "may", "might", "must",
        "not", "no", "yes", "there", "here", "what", "which", "who", "whom", "whose",
        "'s", "'re", "'m", "'ve", "'ll", "'d", "n't",
    };

    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return TermNormalizer.Normalize(text).Trim(TrimmedPunctuation);
    }

    public static IReadOnlyList<string> Words(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return WordToken().Matches(TermNormalizer.Normalize(text)).Select(m => m.Value).ToList();
    }

    public static bool IsFunctionWord(string word) => FunctionWords.Contains(word);

    // Possible base forms of an inflected word by regular English spelling rules, most likely first.
    public static IReadOnlyList<string> RegularBaseForms(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        List<string> forms = [];
        void Add(string stem, string ending = "")
        {
            string form = stem + ending;
            if (stem.Length >= MinStemLength && form != word && !forms.Contains(form))
            {
                forms.Add(form);
            }
        }

        if (word.EndsWith("ies", StringComparison.Ordinal))
        {
            Add(word[..^3], "y");
        }

        if (word.EndsWith("es", StringComparison.Ordinal))
        {
            Add(word[..^2]);
        }

        if (word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal))
        {
            Add(word[..^1]);
        }

        foreach (string suffix in (string[])["ied", "ier", "iest"])
        {
            if (word.EndsWith(suffix, StringComparison.Ordinal))
            {
                Add(word[..^suffix.Length], "y");
            }
        }

        foreach (string suffix in (string[])["ing", "ed", "er", "est"])
        {
            if (!word.EndsWith(suffix, StringComparison.Ordinal))
            {
                continue;
            }

            string stem = word[..^suffix.Length];
            Add(stem);
            Add(stem, "e");
            if (stem.Length > MinStemLength && stem[^1] == stem[^2])
            {
                Add(stem[..^1]);
            }
        }

        return forms;
    }

    private static readonly char[] TrimmedPunctuation = ['.', ',', ';', ':', '!', '?', '"', '\'', '(', ')', '[', ']', '-'];

    [GeneratedRegex(@"\p{L}+(?:['-]\p{L}+)*")]
    private static partial Regex WordToken();
}