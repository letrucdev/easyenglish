using EasyEnglish.Core.Language;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Dictionary;

// Text rules shared by the dictionary writer and the lookup, so both normalise words the same way.
public static class DictionaryText
{
    private const int MinStemLength = 2;
    private const string PluralIes = "ies";
    private const string PluralEs = "es";
    private const string PluralS = "s";
    private const string DoubleS = "ss";
    private const string StemY = "y";
    private const string StemE = "e";
    // Suffixes after which a "y" stem comes back (cried, happier, happiest), and the regular ones (walking, walked).
    private static readonly string[] YSuffixes = ["ied", "ier", "iest"];
    private static readonly string[] RegularSuffixes = ["ing", "ed", "er", "est"];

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
        return TermNormalizer.Normalize(text).Trim(TextRules.WordEdgePunctuation);
    }

    public static IReadOnlyList<string> Words(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return TextRules.Words(TermNormalizer.Normalize(text));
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

        if (word.EndsWith(PluralIes, StringComparison.Ordinal))
        {
            Add(word[..^PluralIes.Length], StemY);
        }

        if (word.EndsWith(PluralEs, StringComparison.Ordinal))
        {
            Add(word[..^PluralEs.Length]);
        }

        if (word.EndsWith(PluralS, StringComparison.Ordinal) && !word.EndsWith(DoubleS, StringComparison.Ordinal))
        {
            Add(word[..^PluralS.Length]);
        }

        foreach (string suffix in YSuffixes)
        {
            if (word.EndsWith(suffix, StringComparison.Ordinal))
            {
                Add(word[..^suffix.Length], StemY);
            }
        }

        foreach (string suffix in RegularSuffixes)
        {
            if (!word.EndsWith(suffix, StringComparison.Ordinal))
            {
                continue;
            }

            string stem = word[..^suffix.Length];
            Add(stem);
            Add(stem, StemE);
            if (stem.Length > MinStemLength && stem[^1] == stem[^2])
            {
                Add(stem[..^1]);
            }
        }

        return forms;
    }

}