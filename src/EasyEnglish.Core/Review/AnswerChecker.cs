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

// Typed answers are shown against the expected one and rated by the learner (phase 2, Q5); nothing is graded here.
public static class AnswerChecker
{
    public static AnswerCheck Check(string expected, string typed)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(typed);
        string want = Normalize(expected);
        string got = Normalize(typed);
        if (want == got)
        {
            return new AnswerCheck(true, true, want.Length == 0 ? [] : [new DiffSegment(want, DiffKind.Same)]);
        }

        IReadOnlyList<DiffSegment> segments = Diff(want, got);
        int edits = segments.Where(s => s.Kind != DiffKind.Same).Sum(s => s.Text.Length);
        bool isClose = got.Length > 0 && edits <= Math.Max(1, want.Length / 5);
        return new AnswerCheck(false, isClose, segments);
    }

    // Case, repeated spaces, curly quotes and end punctuation do not make an answer wrong.
    public static string Normalize(string text) => TermNormalizer.Normalize(text).TrimEnd('.', ',', '!', '?', ';', ':').TrimEnd();

    private static List<DiffSegment> Diff(string expected, string typed)
    {
        // Longest common subsequence over characters; answers are short, so the table stays small.
        int[,] lcs = new int[expected.Length + 1, typed.Length + 1];
        for (int i = expected.Length - 1; i >= 0; i--)
        {
            for (int j = typed.Length - 1; j >= 0; j--)
            {
                lcs[i, j] = expected[i] == typed[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        List<DiffSegment> segments = [];
        int a = 0;
        int b = 0;
        while (a < expected.Length || b < typed.Length)
        {
            if (a < expected.Length && b < typed.Length && expected[a] == typed[b])
            {
                Append(segments, expected[a], DiffKind.Same);
                a++;
                b++;
            }
            else if (b < typed.Length && (a == expected.Length || lcs[a, b + 1] >= lcs[a + 1, b]))
            {
                Append(segments, typed[b], DiffKind.Extra);
                b++;
            }
            else
            {
                Append(segments, expected[a], DiffKind.Missing);
                a++;
            }
        }

        return segments;
    }

    private static void Append(List<DiffSegment> segments, char character, DiffKind kind)
    {
        if (segments.Count > 0 && segments[^1].Kind == kind)
        {
            segments[^1] = segments[^1] with { Text = segments[^1].Text + character };
        }
        else
        {
            segments.Add(new DiffSegment(character.ToString(), kind));
        }
    }
}