using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class ReviewServiceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 2, 8, 30, 0, TimeSpan.Zero);
    private static readonly string[] FirstThreeSaved = ["word0", "word1", "word2"];
    private static readonly string[] DueThenNew = ["early", "late", "fresh"];
    private static readonly string[] FirstTwoDue = ["first", "second"];

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private NotebookService notebook = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Start);
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        notebook = new NotebookService(database, new FixedReviewOptions(ReviewOptions.Default), clock) { EnableFuzzing = false };
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task BuildQueueAsync_NewItems_AreLimitedPerDayInSavedOrder()
    {
        for (int i = 0; i < 5; i++)
        {
            await SaveAsync($"word{i}");
            clock.Advance(TimeSpan.FromSeconds(1));
        }

        ReviewService service = Service(newPerDay: 3);

        IReadOnlyList<ReviewQuestion> queue = await service.BuildQueueAsync();

        CollectionAssert.AreEqual(FirstThreeSaved, queue.Select(q => q.Term).ToArray());
        Assert.AreEqual(new ReviewCounts(0, 3), await service.GetCountsAsync());
    }

    [TestMethod]
    public async Task BuildQueueAsync_NewItemsReviewedToday_UseUpTheDailyLimit()
    {
        long first = await SaveAsync("word0");
        await SaveAsync("word1");
        await SaveAsync("word2");
        ReviewService service = Service(newPerDay: 2);

        await service.AnswerAsync(first, ReviewRating.Good, QuestionType.Meaning);
        IReadOnlyList<ReviewQuestion> queue = await service.BuildQueueAsync();

        // word0 is still learning (due in 10 minutes), so only one more new item is allowed today.
        Assert.AreEqual("word1", Assert.ContainsSingle(queue).Term);
    }

    [TestMethod]
    public async Task BuildQueueAsync_NextDay_AllowsNewItemsAgain()
    {
        long first = await SaveAsync("word0");
        await SaveAsync("word1");
        ReviewService service = Service(newPerDay: 1);
        await service.AnswerAsync(first, ReviewRating.Easy, QuestionType.Meaning);
        Assert.AreEqual(0, (await service.BuildQueueAsync()).Count);

        clock.Advance(TimeSpan.FromDays(1));

        Assert.IsTrue((await service.BuildQueueAsync()).Any(q => q.Term == "word1"));
    }

    [TestMethod]
    public async Task BuildQueueAsync_DueCards_ComeFirstMostOverdueFirst()
    {
        long early = await SaveAsync("early");
        long late = await SaveAsync("late");
        await SaveAsync("fresh");
        ReviewService service = Service(newPerDay: 15);
        await service.AnswerAsync(early, ReviewRating.Easy, QuestionType.Meaning);
        clock.Advance(TimeSpan.FromMinutes(1));
        await service.AnswerAsync(late, ReviewRating.Easy, QuestionType.Meaning);

        clock.Advance(TimeSpan.FromDays(60));
        IReadOnlyList<ReviewQuestion> queue = await service.BuildQueueAsync();

        CollectionAssert.AreEqual(DueThenNew, queue.Select(q => q.Term).ToArray());
        Assert.AreEqual(new ReviewCounts(2, 1), await service.GetCountsAsync());
    }

    [TestMethod]
    public async Task GetDueQuestionsAsync_DueAndNewItems_ReturnsDueOnlyMostOverdueFirstUpToMax()
    {
        long first = await SaveAsync("first");
        long second = await SaveAsync("second");
        long third = await SaveAsync("third");
        await SaveAsync("fresh");
        ReviewService service = Service(newPerDay: 15);
        foreach (long id in new[] { first, second, third })
        {
            await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning);
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        clock.Advance(TimeSpan.FromDays(60));
        IReadOnlyList<ReviewQuestion> questions = await service.GetDueQuestionsAsync(max: 2);

        CollectionAssert.AreEqual(FirstTwoDue, questions.Select(q => q.Term).ToArray());
    }

    [TestMethod]
    public async Task HasReviewedSinceAsync_OnlyALookupSince_ReturnsFalse()
    {
        long id = await SaveAsync("looked");
        ReviewService service = Service(newPerDay: 15);
        await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning);
        DateTimeOffset reminder = clock.GetUtcNow().AddMinutes(1);
        clock.Advance(TimeSpan.FromDays(30));

        // Saving the learned item again records a Lookup lapse (D11), which is not a review.
        await SaveAsync("looked");

        Assert.IsFalse(await service.HasReviewedSinceAsync(reminder));
        await service.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning);
        Assert.IsTrue(await service.HasReviewedSinceAsync(reminder));
    }

    [TestMethod]
    public async Task GetQuestionAsync_DeletedItem_ReturnsNull()
    {
        long id = await SaveAsync("gone");
        ReviewService service = Service(newPerDay: 15);
        Assert.AreEqual("gone", (await service.GetQuestionAsync(id))!.Term);

        await notebook.DeleteAsync(id);

        Assert.IsNull(await service.GetQuestionAsync(id));
    }

    [TestMethod]
    public async Task AnswerAsync_LearningStep_AsksAgainInTheSameSession()
    {
        long id = await SaveAsync("resilient");
        ReviewService service = Service(newPerDay: 15);

        AnswerResult result = await service.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning);

        Assert.IsNotNull(result.AskAgain);
        Assert.AreEqual(id, result.AskAgain.ItemId);
        // Reps moved on, so the next question type differs from the first one.
        Assert.AreNotEqual(QuestionType.Meaning, result.AskAgain.Type);
    }

    [TestMethod]
    public async Task AnswerAsync_Easy_DoesNotAskAgainAndWritesALog()
    {
        long id = await SaveAsync("resilient");
        ReviewService service = Service(newPerDay: 15);

        AnswerResult result = await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning);

        Assert.IsNull(result.AskAgain);
        Assert.AreEqual(CardState.Review, result.Card.State);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        ReviewLog log = await db.ReviewLogs.SingleAsync();
        Assert.AreEqual(id, log.ItemId);
        Assert.AreEqual(ReviewRating.Easy, log.Rating);
        Assert.AreEqual(CardState.New, log.StateBefore);
    }

    [TestMethod]
    public async Task GetNextDueAsync_ReturnsEarliestDueOfLearnedCards()
    {
        long id = await SaveAsync("resilient");
        await SaveAsync("fresh");
        ReviewService service = Service(newPerDay: 15);
        AnswerResult result = await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning);

        Assert.AreEqual(result.Card.Due, await service.GetNextDueAsync());
    }

    [TestMethod]
    public async Task PreviewIntervals_NewCard_GivesOneLabelPerRating()
    {
        ReviewService service = Service(newPerDay: 15);

        IReadOnlyDictionary<ReviewRating, TimeSpan> intervals = service.PreviewIntervals(CardMemory.New(Start));

        Assert.AreEqual(TimeSpan.FromMinutes(1), intervals[ReviewRating.Again]);
        Assert.AreEqual(TimeSpan.FromMinutes(10), intervals[ReviewRating.Good]);
        Assert.IsGreaterThanOrEqualTo(TimeSpan.FromDays(1), intervals[ReviewRating.Easy]);
    }

    private ReviewService Service(int newPerDay) =>
        new(database, new FixedReviewOptions(ReviewOptions.Default with { NewItemsPerDay = newPerDay }), clock) { EnableFuzzing = false };

    private async Task<long> SaveAsync(string term) =>
        (await notebook.SaveAsync(new NotebookEntry(ItemKind.Word, term, "nghĩa", null, new EntryContext($"A {term} here.", null, null)))).ItemId;
}