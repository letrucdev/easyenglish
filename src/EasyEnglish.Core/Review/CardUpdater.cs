namespace EasyEnglish.Core.Review;

public sealed record CardUpdate(ReviewLog Log, bool IsLapse, bool BecameLeech);

// Applies one answer (or a lookup, D11) to a card: FSRS state, counters, leech tag (D22) and the review log row.
public static class CardUpdater
{
    // D22: tagged "Often forgotten" after this many lapses.
    public const int LeechLapses = 6;

    public static CardUpdate Apply(ReviewCard card, ReviewRating rating, QuestionType questionType, DateTimeOffset now, ReviewScheduler scheduler)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(scheduler);
        CardState before = card.State;
        int elapsedDays = card.LastReview is DateTimeOffset last ? Math.Max(0, (now - last).Days) : 0;

        CardMemory after = scheduler.Review(card.Memory, rating, now);
        card.Apply(after);
        card.Reps++;

        // A lapse is forgetting something already learned: failing a card in review, or looking it up again.
        bool isLapse = rating == ReviewRating.Again
            && (before == CardState.Review || (questionType == QuestionType.Lookup && before != CardState.New));
        bool becameLeech = false;
        if (isLapse)
        {
            card.Lapses++;
            if (!card.IsLeech && card.Lapses >= LeechLapses)
            {
                card.IsLeech = true;
                becameLeech = true;
            }
        }

        ReviewLog log = new()
        {
            ItemId = card.ItemId,
            Rating = rating,
            QuestionType = questionType,
            ReviewedAt = now,
            ElapsedDays = elapsedDays,
            ScheduledDays = Math.Max(0, (after.Due - now).Days),
            StateBefore = before,
        };
        return new CardUpdate(log, isLapse, becameLeech);
    }
}