namespace EasyEnglish.Core.Review;

// The learner's review settings, clamped here and nowhere else (D18, D54).
public sealed record ReviewOptions
{
    public const double MinRetention = 0.70;
    public const double MaxRetention = 0.97;
    public const int MaxNewItemsPerDay = 200;

    public ReviewOptions(double desiredRetention, int newItemsPerDay, bool enableFuzzing = true)
    {
        DesiredRetention = Math.Clamp(desiredRetention, MinRetention, MaxRetention);
        NewItemsPerDay = Math.Clamp(newItemsPerDay, 0, MaxNewItemsPerDay);
        EnableFuzzing = enableFuzzing;
    }

    // D18: 90 % retention; phase 2 Q4: 15 new items a day, no cap on due reviews.
    public static ReviewOptions Default { get; } = new(0.90, 15);

    public double DesiredRetention { get; }

    public int NewItemsPerDay { get; }

    // D51: fuzz spreads due dates apart in the app; the tests turn it off to compare exact intervals.
    public bool EnableFuzzing { get; }

    public ReviewScheduler CreateScheduler() => new(DesiredRetention, EnableFuzzing);
}

public interface IReviewOptionsSource
{
    ReviewOptions Current { get; }
}