using System.Text.RegularExpressions;

namespace EasyEnglish.Core.Language;

public enum SelectionKind
{
    Empty,
    Word,
    Phrase,
    Sentence,
    Paragraph,
}

public sealed record ClassifiedSelection(SelectionKind Kind, string Text, IReadOnlyList<string> Sentences);

public static partial class SelectionClassifier
{
    // Longer selections without sentence punctuation are treated as sentences, not phrases.
    public const int MaxPhraseWords = 5;

    public static ClassifiedSelection Classify(string? selection)
    {
        string text = TextRules.CollapseWhitespace(selection ?? string.Empty);
        if (!Letter().IsMatch(text))
        {
            return new ClassifiedSelection(SelectionKind.Empty, string.Empty, []);
        }

        IReadOnlyList<string> sentences = SentenceSplitter.Split(text);
        if (sentences.Count > 1)
        {
            return new ClassifiedSelection(SelectionKind.Paragraph, text, sentences);
        }

        int words = TextRules.CountWords(text);
        bool endsLikeSentence = SentenceEnd().IsMatch(text);
        SelectionKind kind = words switch
        {
            1 => SelectionKind.Word,
            <= MaxPhraseWords when !endsLikeSentence => SelectionKind.Phrase,
            _ => SelectionKind.Sentence,
        };
        string trimmed = kind is SelectionKind.Word or SelectionKind.Phrase ? text.Trim(TextRules.WordEdgePunctuation) : text;
        return new ClassifiedSelection(kind, trimmed, [text]);
    }

    [GeneratedRegex(@"\p{L}")]
    private static partial Regex Letter();

    [GeneratedRegex(@"[.!?][""'”’)]*$")]
    private static partial Regex SentenceEnd();
}