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