using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Notebook;

public sealed class NotebookItem
{
    public long Id { get; set; }

    public ItemKind Kind { get; set; }

    public required string Term { get; set; }

    public required string NormalizedTerm { get; set; }

    public required string Meaning { get; set; }

    // The AI explanation is shown as a whole and never queried, so it is kept as one JSON document.
    public string? ExplanationJson { get; set; }

    // The latest AI memory hook asked for an often-forgotten item (D22); a whole document, like ExplanationJson.
    public string? MemoryHookJson { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<ItemContext> Contexts { get; } = [];

    public ReviewCard? Card { get; set; }

    public List<ReviewLog> ReviewLogs { get; } = [];
}