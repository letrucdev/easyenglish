namespace EasyEnglish.Core.Review;

// Heard: the recognised text closest to the expected one; Check: it compared with the expected text.
public sealed record SpokenCheck(string Heard, AnswerCheck Check);

// A spoken answer is judged on what Windows speech recognition heard, its best guess and its alternates, compared
// like a dictation (D20, D115). As with typed answers, the learner rates themselves (D55).
public static class SpokenAnswerChecker
{
    // Null when nothing was heard. Among equally good matches the recogniser's own order wins.
    public static SpokenCheck? Check(string expected, IReadOnlyList<string> heard)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(heard);
        return heard
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Select(text => new SpokenCheck(text, AnswerChecker.Check(expected, text, ignorePunctuation: true)))
            .OrderByDescending(spoken => spoken.Check.IsExact)
            .ThenByDescending(spoken => spoken.Check.IsClose)
            .ThenBy(spoken => spoken.Check.Segments.Where(s => s.Kind != DiffKind.Same).Sum(s => s.Text.Length))
            .FirstOrDefault();
    }
}