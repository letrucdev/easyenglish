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

public sealed record SaveReceipt(SaveOutcome Outcome, long ItemId, long? ContextId);

public sealed record ExistingItem(long Id, DateTimeOffset CreatedAt);