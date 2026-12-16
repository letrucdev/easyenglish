using FsrsSharp.Configuration;
using FsrsSharp.Core;

using FsrsCard = FsrsSharp.Models.Card;
using FsrsRating = FsrsSharp.Models.Rating;
using FsrsState = FsrsSharp.Models.State;

namespace EasyEnglish.Core.Review;

// FSRS-6 through Fsrs.Sharp (decision D51), checked against the py-fsrs reference vectors in the tests.
public sealed class ReviewScheduler
{
    private readonly Scheduler scheduler;

    public ReviewScheduler(double desiredRetention, bool enableFuzzing = true)
    {
        DesiredRetention = Math.Clamp(desiredRetention, ReviewOptions.MinRetention, ReviewOptions.MaxRetention);
        scheduler = new Scheduler(new FsrsConfig
        {
            DesiredRetention = DesiredRetention,
            EnableFuzzing = enableFuzzing,
        });
    }

    public double DesiredRetention { get; }

    public CardMemory Review(CardMemory card, ReviewRating rating, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(card);
        FsrsCard reviewed = scheduler.ReviewCard(ToFsrs(card), ToFsrs(rating), now.ToUniversalTime()).Card;
        return new CardMemory(FromFsrs(reviewed.State), reviewed.Step, reviewed.Stability, reviewed.Difficulty, reviewed.Due, reviewed.LastReview);
    }

    public double Retrievability(CardMemory card, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.State == CardState.New ? 0 : scheduler.GetCardRetrievability(ToFsrs(card), now.ToUniversalTime());
    }

    private static FsrsCard ToFsrs(CardMemory card) =>
        new(null, ToFsrs(card.State), card.State == CardState.Review ? null : card.Step ?? 0, card.Stability, card.Difficulty, card.Due.ToUniversalTime(), card.LastReview?.ToUniversalTime());

    private static FsrsRating ToFsrs(ReviewRating rating) => rating switch
    {
        ReviewRating.Again => FsrsRating.Again,
        ReviewRating.Hard => FsrsRating.Hard,
        ReviewRating.Good => FsrsRating.Good,
        ReviewRating.Easy => FsrsRating.Easy,
        _ => throw new ArgumentOutOfRangeException(nameof(rating), rating, null),
    };

    private static FsrsState ToFsrs(CardState state) => state switch
    {
        CardState.New => FsrsState.New,
        CardState.Learning => FsrsState.Learning,
        CardState.Review => FsrsState.Review,
        CardState.Relearning => FsrsState.Relearning,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    private static CardState FromFsrs(FsrsState state) => state switch
    {
        FsrsState.New => CardState.New,
        FsrsState.Learning => CardState.Learning,
        FsrsState.Review => CardState.Review,
        FsrsState.Relearning => CardState.Relearning,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };
}