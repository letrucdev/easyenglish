namespace EasyEnglish.Core.Notebook;

// Column sizes of the notebook; SQLite does not enforce them, so every write path clips to them through Clip.
public static class NotebookLimits
{
    public const int TermMaxLength = 1000;
    public const int MeaningMaxLength = 2000;
    public const int SentenceMaxLength = 2000;
    public const int SurfaceFormMaxLength = 200;
    public const int SourceAppMaxLength = 260;

    // Saved and imported text comes from the AI, the dictionary or a file, so an overlong value is shortened, not lost.
    public static string Clip(string text, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length <= maxLength ? text : text[..maxLength];
    }

    public static string? ClipOrNull(string? text, int maxLength) => text is null ? null : Clip(text, maxLength);

    // The stored NormalizedTerm of a term (D76); lookups and writes use the same key.
    public static string TermKey(string term) => Clip(TermNormalizer.Normalize(term), TermMaxLength);
}