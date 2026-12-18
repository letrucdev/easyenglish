namespace EasyEnglish.Core.Review;

// Applies one answer (or a lookup, D11) to a card: FSRS state, counters, leech tag (D22) and the review log row.
public static class CardUpdater
{
    // D22: tagged "Often forgotten" after this many lapses.
    public const int LeechLapses = 6;

    public static ReviewLog Apply(ReviewCard card, ReviewRating rating, QuestionType questionType, DateTimeOffset now, ReviewScheduler scheduler)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(scheduler);
        CardState before = card.State;
        int elapsedDays = card.LastReview is DateTimeOffset last ? Math.Max(0, (now - last).Days) : 0;

        CardMemory after = scheduler.Review(card.Memory, rating, now);
        card.Apply(after);
        card.Reps++;

        // D56, D82: a lapse is forgetting something already learned (in review); failing or looking up a card still
        // in its learning steps is not.
        if (rating == ReviewRating.Again && before == CardState.Review)
        {
            card.Lapses++;
            card.IsLeech |= card.Lapses >= LeechLapses;
        }

        return new ReviewLog
        {
            ItemId = card.ItemId,
            Rating = rating,
            QuestionType = questionType,
            ReviewedAt = now,
            ElapsedDays = elapsedDays,
            ScheduledDays = Math.Max(0, (after.Due - now).Days),
            StateBefore = before,
        };
    }
}