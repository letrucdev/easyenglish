namespace EasyEnglish.Core.Review;

public sealed record ReviewOptions(double DesiredRetention, int NewItemsPerDay)
{
    public const double MinRetention = 0.70;
    public const double MaxRetention = 0.97;
    public const int MaxNewItemsPerDay = 200;

    // D18: 90 % retention; phase 2 Q4: 15 new items a day, no cap on due reviews.
    public static ReviewOptions Default { get; } = new(0.90, 15);

    public ReviewOptions Clamp() => new(
        Math.Clamp(DesiredRetention, MinRetention, MaxRetention),
        Math.Clamp(NewItemsPerDay, 0, MaxNewItemsPerDay));
}

public interface IReviewOptionsSource
{
    ReviewOptions Current { get; }
}

public sealed class FixedReviewOptions(ReviewOptions options) : IReviewOptionsSource
{
    public ReviewOptions Current { get; } = options;
}