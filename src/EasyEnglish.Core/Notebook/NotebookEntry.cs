using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Notebook;

public sealed record NotebookEntry(
    ItemKind Kind,
    string Term,
    string Meaning,
    string? ExplanationJson,
    EntryContext? Context);

public sealed record EntryContext(string Sentence, string? SurfaceForm, string? SourceApp);

public enum SaveOutcome
{
    Created,
    MergedIntoExisting,
}

// CardBefore, LookupLogId and RepsAfter are set when a merge counted as a lapse (D11), so that undo can put the card
// back unless it was answered since (RepsAfter no longer matches).
public sealed record SaveReceipt(SaveOutcome Outcome, long ItemId, long? ContextId, CardSnapshot? CardBefore = null, long? LookupLogId = null, int? RepsAfter = null);

public sealed record ExistingItem(long Id, DateTimeOffset CreatedAt);

public sealed record NotebookQuery(string? Search = null, ItemKind? Kind = null, bool OnlyLeeches = false);

public sealed record NotebookRow(
    long Id,
    ItemKind Kind,
    string Term,
    string Meaning,
    DateTimeOffset CreatedAt,
    CardState State,
    DateTimeOffset Due,
    int Lapses,
    bool IsLeech);

public sealed record NotebookDetail(
    long Id,
    ItemKind Kind,
    string Term,
    string Meaning,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ItemContext> Contexts,
    CardSnapshot Card,
    string? MemoryHook,
    IReadOnlyList<HookExample> HookExamples);