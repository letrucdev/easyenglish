using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

// Reference vectors from py-fsrs tests/test_basic.py (https://github.com/open-spaced-repetition/py-fsrs), FSRS-6 default
// parameters, fuzz off. They decide whether Fsrs.Sharp can be used (phase 2 assessment, Q1).
[TestClass]
public sealed class ReviewSchedulerTests
{
    private static readonly DateTimeOffset Start = new(2022, 11, 29, 12, 30, 0, TimeSpan.Zero);

    private static readonly ReviewRating[] TestRatings1 =
    [
        ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good,
        ReviewRating.Again, ReviewRating.Again,
        ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good,
    ];

    private static readonly int[] ExpectedIntervals = [0, 2, 11, 46, 163, 498, 0, 0, 2, 4, 7, 12, 21];

    private readonly ReviewScheduler scheduler = new(0.9, enableFuzzing: false);

    [TestMethod]
    public void Review_PyFsrsTestReviewCard_MatchesIntervalHistory()
    {
        CardMemory card = CardMemory.New(Start);
        DateTimeOffset now = Start;
        List<int> intervals = [];

        foreach (ReviewRating rating in TestRatings1)
        {
            card = scheduler.Review(card, rating, now);
            intervals.Add((card.Due - card.LastReview!.Value).Days);
            now = card.Due;
        }

        CollectionAssert.AreEqual(ExpectedIntervals, intervals);
    }

    [TestMethod]
    public void Review_PyFsrsTestMemoState_MatchesStabilityAndDifficulty()
    {
        ReviewRating[] ratings = [ReviewRating.Again, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good, ReviewRating.Good];
        int[] gaps = [0, 0, 1, 3, 8, 21];
        CardMemory card = CardMemory.New(Start);
        DateTimeOffset now = Start;

        for (int i = 0; i < ratings.Length; i++)
        {
            now = now.AddDays(gaps[i]);
            card = scheduler.Review(card, ratings[i], now);
        }

        Assert.AreEqual(53.62691, card.Stability!.Value, 1e-4);
        Assert.AreEqual(6.3574867, card.Difficulty!.Value, 1e-4);
    }

    [TestMethod]
    public void Review_PyFsrsRepeatedEasyReviews_ReachMinimumDifficulty()
    {
        CardMemory card = CardMemory.New(Start);

        for (int i = 0; i < 10; i++)
        {
            card = scheduler.Review(card, ReviewRating.Easy, Start.AddTicks(i * 10));
        }

        Assert.AreEqual(1.0, card.Difficulty!.Value);
    }

    [TestMethod]
    [DataRow(ReviewRating.Again, 60, CardState.Learning)]
    [DataRow(ReviewRating.Hard, 330, CardState.Learning)]
    [DataRow(ReviewRating.Good, 600, CardState.Learning)]
    public void Review_NewCard_FollowsLearningSteps(ReviewRating rating, int expectedSeconds, CardState expectedState)
    {
        CardMemory card = scheduler.Review(CardMemory.New(Start), rating, Start);

        Assert.AreEqual(expectedState, card.State);
        Assert.AreEqual(expectedSeconds, (card.Due - Start).TotalSeconds, 1);
    }

    [TestMethod]
    public void Review_NewCardRatedEasy_GoesToReviewForAtLeastADay()
    {
        CardMemory card = scheduler.Review(CardMemory.New(Start), ReviewRating.Easy, Start);

        Assert.AreEqual(CardState.Review, card.State);
        Assert.IsNull(card.Step);
        Assert.IsGreaterThanOrEqualTo(1, (card.Due - Start).TotalDays);
    }

    [TestMethod]
    public void Review_ReviewCardRatedAgain_RelearnsInTenMinutes()
    {
        CardMemory card = CardMemory.New(Start);
        card = scheduler.Review(card, ReviewRating.Good, card.Due);
        card = scheduler.Review(card, ReviewRating.Good, card.Due);
        card = scheduler.Review(card, ReviewRating.Good, card.Due);
        DateTimeOffset previousDue = card.Due;

        card = scheduler.Review(card, ReviewRating.Again, card.Due);

        Assert.AreEqual(CardState.Relearning, card.State);
        Assert.AreEqual(0, card.Step);
        Assert.AreEqual(10, (card.Due - previousDue).TotalMinutes, 0.1);
    }

    [TestMethod]
    public void Review_HigherRetention_SchedulesSooner()
    {
        ReviewScheduler strict = new(0.97, enableFuzzing: false);
        CardMemory card = scheduler.Review(CardMemory.New(Start), ReviewRating.Easy, Start);
        CardMemory strictCard = strict.Review(CardMemory.New(Start), ReviewRating.Easy, Start);

        Assert.IsLessThan(card.Due, strictCard.Due);
    }

    [TestMethod]
    public void Retrievability_NewCard_IsZero()
    {
        Assert.AreEqual(0, scheduler.Retrievability(CardMemory.New(Start), Start));
    }
}