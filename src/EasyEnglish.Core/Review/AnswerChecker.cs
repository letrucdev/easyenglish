using System.Text;

using DiffPlex;
using DiffPlex.Model;

using EasyEnglish.Core.Language;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Review;

public enum DiffKind
{
    Same,

    // In the expected answer but not typed.
    Missing,

    // Typed but not in the expected answer.
    Extra,
}

public sealed record DiffSegment(string Text, DiffKind Kind);

public sealed record AnswerCheck(bool IsExact, bool IsClose, IReadOnlyList<DiffSegment> Segments);

// Typed answers are shown against the expected one and rated by the learner (D55); nothing is graded here.
public static class AnswerChecker
{
    // "Close" allows one wrong letter in five, and always at least one, so a single typo in a short word is close.
    private const int LettersPerAllowedEdit = 5;
    private const int MinAllowedEdits = 1;

    private const char Apostrophe = '\'';

    private static readonly char[] EndPunctuation = ['.', ',', '!', '?', ';', ':'];

    public static AnswerCheck Check(string expected, string typed, bool ignorePunctuation = false)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(typed);
        string want = ignorePunctuation ? WordsOnly(expected) : Normalize(expected);
        string got = ignorePunctuation ? WordsOnly(typed) : Normalize(typed);
        if (want == got)
        {
            return new AnswerCheck(true, true, want.Length == 0 ? [] : [new DiffSegment(want, DiffKind.Same)]);
        }

        IReadOnlyList<DiffSegment> segments = Diff(want, got);
        int edits = segments.Where(s => s.Kind != DiffKind.Same).Sum(s => s.Text.Length);
        bool isClose = got.Length > 0 && edits <= Math.Max(MinAllowedEdits, want.Length / LettersPerAllowedEdit);
        return new AnswerCheck(false, isClose, segments);
    }

    // Case, repeated spaces, curly quotes and end punctuation do not make an answer wrong.
    public static string Normalize(string text) => TermNormalizer.Normalize(text).TrimEnd(EndPunctuation).TrimEnd();

    // What can be heard: punctuation becomes a space, so "well-known" and "well known" match, except the apostrophe
    // inside a word ("don't"), which is spoken.
    public static string WordsOnly(string text)
    {
        string normalized = TermNormalizer.Normalize(text);
        StringBuilder words = new(normalized.Length);
        for (int i = 0; i < normalized.Length; i++)
        {
            char c = normalized[i];
            bool spokenApostrophe = c == Apostrophe && i > 0 && i < normalized.Length - 1
                && char.IsLetter(normalized[i - 1]) && char.IsLetter(normalized[i + 1]);
            words.Append(char.IsPunctuation(c) && !spokenApostrophe ? ' ' : c);
        }

        return TextRules.CollapseWhitespace(words.ToString());
    }

    // Letter-by-letter difference from DiffPlex (D78): https://github.com/mmanela/diffplex
    private static List<DiffSegment> Diff(string expected, string typed)
    {
        DiffResult result = Differ.Instance.CreateCharacterDiffs(expected, typed, ignoreWhitespace: false);
        List<DiffSegment> segments = [];
        int position = 0;
        foreach (DiffBlock block in result.DiffBlocks)
        {
            Add(segments, expected[position..block.DeleteStartA], DiffKind.Same);
            Add(segments, expected.Substring(block.DeleteStartA, block.DeleteCountA), DiffKind.Missing);
            Add(segments, typed.Substring(block.InsertStartB, block.InsertCountB), DiffKind.Extra);
            position = block.DeleteStartA + block.DeleteCountA;
        }

        Add(segments, expected[position..], DiffKind.Same);
        return segments;
    }

    private static void Add(List<DiffSegment> segments, string text, DiffKind kind)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (segments.Count > 0 && segments[^1].Kind == kind)
        {
            segments[^1] = segments[^1] with { Text = segments[^1].Text + text };
        }
        else
        {
            segments.Add(new DiffSegment(text, kind));
        }
    }
}