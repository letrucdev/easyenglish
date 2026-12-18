using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Reminders;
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

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private NotebookService notebook = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Start);
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        notebook = new NotebookService(database, new FixedReviewOptions(), clock);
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

        await service.AnswerAsync(first, ReviewRating.Good, QuestionType.Meaning, database.Reps(first));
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
        await service.AnswerAsync(first, ReviewRating.Easy, QuestionType.Meaning, database.Reps(first));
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
        await service.AnswerAsync(early, ReviewRating.Easy, QuestionType.Meaning, database.Reps(early));
        clock.Advance(TimeSpan.FromMinutes(1));
        await service.AnswerAsync(late, ReviewRating.Easy, QuestionType.Meaning, database.Reps(late));

        clock.Advance(TimeSpan.FromDays(60));
        IReadOnlyList<ReviewQuestion> queue = await service.BuildQueueAsync();

        CollectionAssert.AreEqual(DueThenNew, queue.Select(q => q.Term).ToArray());
        Assert.AreEqual(new ReviewCounts(2, 1), await service.GetCountsAsync());
    }

    [TestMethod]
    public async Task GetNotificationQuestionAsync_DueAndNewItems_AsksTheMostOverdueDueItem()
    {
        ReviewService service = await ThreeDueAndOneNewAsync();

        ReviewQuestion? question = await service.GetNotificationQuestionAsync(answered: 0);

        Assert.AreEqual("first", question?.Term);
    }

    [TestMethod]
    public async Task GetNotificationQuestionAsync_ThreeAnswered_AsksNoMore()
    {
        ReviewService service = await ThreeDueAndOneNewAsync();

        Assert.IsNotNull(await service.GetNotificationQuestionAsync(answered: ReminderPlan.MaxNotificationReviews - 1));
        Assert.IsNull(await service.GetNotificationQuestionAsync(answered: ReminderPlan.MaxNotificationReviews));
    }

    [TestMethod]
    public async Task GetNotificationQuestionAsync_OnlyNewItems_AsksNothing()
    {
        await SaveAsync("fresh");
        ReviewService service = Service(newPerDay: 15);

        Assert.IsNull(await service.GetNotificationQuestionAsync(answered: 0));
    }

    [TestMethod]
    public async Task GetDueQuestionAsync_ReviewedMeanwhile_ReturnsNull()
    {
        ReviewService service = await ThreeDueAndOneNewAsync();
        ReviewQuestion asked = (await service.GetNotificationQuestionAsync(answered: 0))!;
        Assert.IsNotNull(await service.GetDueQuestionAsync(asked.ItemId, asked.Type));

        await service.AnswerAsync(asked.ItemId, ReviewRating.Good, asked.Type, database.Reps(asked.ItemId));

        Assert.IsNull(await service.GetDueQuestionAsync(asked.ItemId, asked.Type));
    }

    [TestMethod]
    public async Task HasReviewedSinceAsync_OnlyALookupSince_ReturnsFalse()
    {
        long id = await SaveAsync("looked");
        ReviewService service = Service(newPerDay: 15);
        await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning, database.Reps(id));
        DateTimeOffset reminder = clock.GetUtcNow().AddMinutes(1);
        clock.Advance(TimeSpan.FromDays(30));

        // Saving the learned item again records a Lookup lapse (D11), which is not a review.
        await SaveAsync("looked");

        Assert.IsFalse(await service.HasReviewedSinceAsync(reminder));
        await service.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, database.Reps(id));
        Assert.IsTrue(await service.HasReviewedSinceAsync(reminder));
    }

    [TestMethod]
    public async Task AnswerAsync_DeletedItem_ReturnsNull()
    {
        long id = await SaveAsync("gone");
        ReviewService service = Service(newPerDay: 15);
        await notebook.DeleteAsync(id);

        Assert.IsNull(await service.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, database.Reps(id)));
    }

    [TestMethod]
    public async Task GetDueQuestionAsync_DeletedItem_ReturnsNull()
    {
        ReviewService service = await ThreeDueAndOneNewAsync();
        ReviewQuestion asked = (await service.GetNotificationQuestionAsync(answered: 0))!;

        await notebook.DeleteAsync(asked.ItemId);

        Assert.IsNull(await service.GetDueQuestionAsync(asked.ItemId, asked.Type));
    }

    [TestMethod]
    public async Task AnswerAsync_LearningStep_AsksAgainInTheSameSession()
    {
        long id = await SaveAsync("resilient");
        ReviewService service = Service(newPerDay: 15);

        AnswerResult result = (await service.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, database.Reps(id)))!;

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

        AnswerResult result = (await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning, database.Reps(id)))!;

        Assert.IsNull(result.AskAgain);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(CardState.Review, (await db.Cards.SingleAsync(c => c.ItemId == id)).State);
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
        await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning, database.Reps(id));

        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual((await db.Cards.SingleAsync(c => c.ItemId == id)).Due, await service.GetNextDueAsync());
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

    [TestMethod]
    public async Task GetCountsAsync_AfterLocalMidnightOnTheSameUtcDay_AllowsNewItemsAgain()
    {
        // D54 "by local day": in Hanoi (UTC+7), 00:30 local is still 17:30 of the previous UTC day.
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("UTC+07", TimeSpan.FromHours(7), "UTC+07", "UTC+07"));
        clock.SetUtcNow(new DateTimeOffset(2026, 12, 2, 16, 30, 0, TimeSpan.Zero));
        long first = await SaveAsync("word0");
        await SaveAsync("word1");
        ReviewService service = Service(newPerDay: 1);
        await service.AnswerAsync(first, ReviewRating.Good, QuestionType.Meaning, database.Reps(first));
        Assert.AreEqual(0, (await service.GetCountsAsync()).New);

        clock.Advance(TimeSpan.FromHours(1));

        Assert.AreEqual(1, (await service.GetCountsAsync()).New);
    }

    private async Task<ReviewService> ThreeDueAndOneNewAsync()
    {
        long[] learned = [await SaveAsync("first"), await SaveAsync("second"), await SaveAsync("third")];
        await SaveAsync("fresh");
        ReviewService service = Service(newPerDay: 15);
        foreach (long id in learned)
        {
            await service.AnswerAsync(id, ReviewRating.Easy, QuestionType.Meaning, database.Reps(id));
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        clock.Advance(TimeSpan.FromDays(60));
        return service;
    }

    [TestMethod]
    public async Task Questions_WithListeningAndSpeaking_AreAskedInTheAppButNeverInNotifications()
    {
        long id = await SaveAsync("first");
        ReviewService plain = Service(newPerDay: 15);
        for (int answered = 0; answered < 3; answered++)
        {
            await plain.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, database.Reps(id));

            // Longer than any interval FSRS gives after a few answers, so the card is due again.
            clock.Advance(TimeSpan.FromDays(3650));
        }

        ReviewService withAudio = new(database, new FixedReviewOptions(new ReviewOptions(ReviewOptions.Default.DesiredRetention, 15, enableFuzzing: false, AudioQuestions.Listening | AudioQuestions.Speaking)), clock);

        // Three answers: the fourth of Meaning, Cloze, TypeWord, Dictation, Speak in the app; Meaning again in a notification.
        Assert.AreEqual(QuestionType.Dictation, (await withAudio.BuildQueueAsync()).Single().Type);
        Assert.AreEqual(QuestionType.Meaning, (await withAudio.GetNotificationQuestionAsync(answered: 0))?.Type);
    }

    private ReviewService Service(int newPerDay) =>
        new(database, new FixedReviewOptions(new ReviewOptions(ReviewOptions.Default.DesiredRetention, newPerDay, enableFuzzing: false)), clock);

    private async Task<long> SaveAsync(string term) =>
        (await notebook.SaveAsync(new NotebookEntry(ItemKind.Word, term, "nghÃ„Â©a", null, new EntryContext($"A {term} here.", null, null)))).ItemId;
}