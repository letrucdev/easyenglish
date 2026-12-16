namespace EasyEnglish.Core.Notebook;

public sealed class ItemContext
{
    public long Id { get; set; }

    public long ItemId { get; set; }

    public required string Sentence { get; set; }

    public string? SurfaceForm { get; set; }

    public string? SourceApp { get; set; }

    public DateTimeOffset CapturedAt { get; set; }
}
public static class ItemContexts
{
    // The sentence the learner met most recently comes first (questions, the notebook detail).
    public static IOrderedEnumerable<ItemContext> NewestFirst(this IEnumerable<ItemContext> contexts) =>
        contexts.OrderByDescending(c => c.CapturedAt).ThenByDescending(c => c.Id);
}