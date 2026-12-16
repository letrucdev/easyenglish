using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class CardUpdaterTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly bool[] LeechOnSixthLapse = [false, false, false, false, false, true, false];

    private readonly ReviewScheduler scheduler = new(0.9, enableFuzzing: false);

    [TestMethod]
    public void Apply_NewCardRatedGood_LogsStateBeforeAndCountsRep()
    {
        ReviewCard card = NewCard();

        CardUpdate update = CardUpdater.Apply(card, ReviewRating.Good, QuestionType.Meaning, Start, scheduler);

        Assert.AreEqual(CardState.Learning, card.State);
        Assert.AreEqual(1, card.Reps);
        Assert.AreEqual(0, card.Lapses);
        Assert.IsFalse(update.IsLapse);
        Assert.AreEqual(CardState.New, update.Log.StateBefore);
        Assert.AreEqual(ReviewRating.Good, update.Log.Rating);
        Assert.AreEqual(QuestionType.Meaning, update.Log.QuestionType);
        Assert.AreEqual(Start, update.Log.ReviewedAt);
        Assert.AreEqual(7, update.Log.ItemId);
    }

    [TestMethod]
    public void Apply_LearningCardRatedAgain_IsNotALapse()
    {
        ReviewCard card = NewCard();
        CardUpdater.Apply(card, ReviewRating.Good, QuestionType.Meaning, Start, scheduler);

        CardUpdate update = CardUpdater.Apply(card, ReviewRating.Again, QuestionType.Meaning, card.Due, scheduler);

        Assert.IsFalse(update.IsLapse);
        Assert.AreEqual(0, card.Lapses);
    }

    [TestMethod]
    public void Apply_ReviewCardRatedAgain_CountsALapse()
    {
        ReviewCard card = ReviewStateCard();

        CardUpdate update = CardUpdater.Apply(card, ReviewRating.Again, QuestionType.Cloze, card.Due, scheduler);

        Assert.IsTrue(update.IsLapse);
        Assert.AreEqual(1, card.Lapses);
        Assert.AreEqual(CardState.Relearning, card.State);
    }

    [TestMethod]
    public void Apply_LookupOfLearningCard_AppliesAgainWithoutALapse()
    {
        ReviewCard card = NewCard();
        CardUpdater.Apply(card, ReviewRating.Good, QuestionType.Meaning, Start, scheduler);

        CardUpdate update = CardUpdater.Apply(card, ReviewRating.Again, QuestionType.Lookup, Start.AddMinutes(3), scheduler);

        Assert.IsFalse(update.IsLapse);
        Assert.AreEqual(0, card.Lapses);
        Assert.AreEqual(ReviewRating.Again, update.Log.Rating);
    }

    [TestMethod]
    public void Apply_SixthLapse_TagsLeechOnce()
    {
        ReviewCard card = ReviewStateCard();
        List<bool> becameLeech = [];

        for (int i = 0; i < 7; i++)
        {
            becameLeech.Add(CardUpdater.Apply(card, ReviewRating.Again, QuestionType.Meaning, card.Due, scheduler).BecameLeech);
            // Back to the Review state before the next lapse.
            CardUpdater.Apply(card, ReviewRating.Good, QuestionType.Meaning, card.Due, scheduler);
        }

        Assert.AreEqual(7, card.Lapses);
        Assert.IsTrue(card.IsLeech);
        CollectionAssert.AreEqual(LeechOnSixthLapse, becameLeech);
    }

    [TestMethod]
    public void Apply_ReviewAfterDays_LogsElapsedAndScheduledDays()
    {
        ReviewCard card = ReviewStateCard();
        DateTimeOffset reviewedAt = card.LastReview!.Value.AddDays(3).AddHours(5);

        CardUpdate update = CardUpdater.Apply(card, ReviewRating.Good, QuestionType.Meaning, reviewedAt, scheduler);

        Assert.AreEqual(3, update.Log.ElapsedDays);
        Assert.AreEqual((card.Due - reviewedAt).Days, update.Log.ScheduledDays);
        Assert.IsGreaterThan(0, update.Log.ScheduledDays);
    }

    private static ReviewCard NewCard()
    {
        ReviewCard card = new() { ItemId = 7 };
        card.Apply(CardMemory.New(Start));
        return card;
    }

    private ReviewCard ReviewStateCard()
    {
        ReviewCard card = NewCard();
        CardUpdater.Apply(card, ReviewRating.Easy, QuestionType.Meaning, Start, scheduler);
        Assert.AreEqual(CardState.Review, card.State);
        return card;
    }
}