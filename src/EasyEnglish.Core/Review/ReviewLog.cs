namespace EasyEnglish.Core.Review;

public sealed class ReviewLog
{
    public long Id { get; set; }

    public long ItemId { get; set; }

    public ReviewRating Rating { get; set; }

    public QuestionType QuestionType { get; set; }

    public DateTimeOffset ReviewedAt { get; set; }

    // Whole days since the previous review (0 for the first one).
    public int ElapsedDays { get; set; }

    // Whole days until the next review that this answer scheduled.
    public int ScheduledDays { get; set; }

    public CardState StateBefore { get; set; }
}