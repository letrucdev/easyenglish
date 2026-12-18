using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;
using EasyEnglish.Core.Tests.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Notebook;

// D89 and database.md section 8: two writes to the same item at once never lose one or apply one twice.
[TestClass]
public sealed class NotebookConcurrencyTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 2, 8, 30, 0, TimeSpan.Zero);
    private static readonly FixedReviewOptions Options = new(new ReviewOptions(ReviewOptions.Default.DesiredRetention, ReviewOptions.Default.NewItemsPerDay, enableFuzzing: false));

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Start);
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task AnswerAsync_SameQuestionAnsweredTwice_RatesOnce()
    {
        ReviewService review = new(database, Options, clock);
        long id = await LearnedItemAsync(review);
        int reps = database.Reps(id);

        AnswerResult? first = await review.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, reps);
        AnswerResult? second = await review.AnswerAsync(id, ReviewRating.Again, QuestionType.Meaning, reps);

        Assert.IsNotNull(first);
        Assert.IsNull(second);
        Assert.AreEqual(reps + 1, database.Reps(id));
        Assert.AreEqual(0, await LapsesAsync(id));
    }

    [TestMethod]
    public async Task AnswerAsync_TwoAtOnce_RatesOnce()
    {
        ReviewService review = new(database, Options, clock);
        long id = await LearnedItemAsync(review);
        int reps = database.Reps(id);
        int logsBefore = await LogCountAsync(id);

        AnswerResult?[] results = await Task.WhenAll(
            review.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, reps),
            review.AnswerAsync(id, ReviewRating.Hard, QuestionType.Meaning, reps));

        Assert.AreEqual(1, results.Count(r => r is not null));
        Assert.AreEqual(reps + 1, database.Reps(id));
        Assert.AreEqual(logsBefore + 1, await LogCountAsync(id));
    }

    [TestMethod]
    public async Task SaveChanges_CardChangedSinceItWasRead_IsRefused()
    {
        long id = (await new NotebookService(database, Options, clock).SaveAsync(Entry("first sentence"))).ItemId;
        await using EasyEnglishDbContext first = database.CreateDbContext();
        await using EasyEnglishDbContext second = database.CreateDbContext();
        ReviewCard mine = await first.Cards.SingleAsync(c => c.ItemId == id);
        ReviewCard theirs = await second.Cards.SingleAsync(c => c.ItemId == id);

        mine.Reps++;
        await first.SaveChangesAsync();
        theirs.Reps++;

        await Assert.ThrowsExactlyAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [TestMethod]
    public async Task SaveAsync_SameTermSavedMeanwhile_MergesInsteadOfFailing()
    {
        RacingFactory factory = new(database);
        NotebookService notebook = new(factory, Options, clock);

        SaveReceipt receipt = await notebook.SaveAsync(Entry("my sentence"));

        Assert.AreEqual(SaveOutcome.MergedIntoExisting, receipt.Outcome);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        NotebookItem item = await db.Items.Include(i => i.Contexts).SingleAsync();
        Assert.AreEqual("my sentence", Assert.ContainsSingle(item.Contexts).Sentence);
    }

    [TestMethod]
    public async Task UndoAsync_CardAnsweredAfterTheLookup_KeepsTheAnswer()
    {
        ReviewService review = new(database, Options, clock);
        NotebookService notebook = new(database, Options, clock);
        long id = await LearnedItemAsync(review);
        SaveReceipt lookup = await notebook.SaveAsync(Entry("looked up again"));
        await review.AnswerAsync(id, ReviewRating.Good, QuestionType.Meaning, database.Reps(id));
        int repsAfterAnswer = database.Reps(id);
        int logsAfterAnswer = await LogCountAsync(id);

        await notebook.UndoAsync(lookup);

        Assert.AreEqual(repsAfterAnswer, database.Reps(id));
        Assert.AreEqual(logsAfterAnswer, await LogCountAsync(id));
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.IsFalse(await db.Contexts.AnyAsync(c => c.Sentence == "looked up again"));
    }

    private async Task<long> LearnedItemAsync(ReviewService review)
    {
        SaveReceipt saved = await new NotebookService(database, Options, clock).SaveAsync(Entry("first sentence"));
        await review.AnswerAsync(saved.ItemId, ReviewRating.Easy, QuestionType.Meaning, database.Reps(saved.ItemId));
        clock.Advance(TimeSpan.FromDays(60));
        return saved.ItemId;
    }

    private async Task<int> LogCountAsync(long id)
    {
        await using EasyEnglishDbContext db = database.CreateDbContext();
        return await db.ReviewLogs.CountAsync(l => l.ItemId == id);
    }

    private async Task<int> LapsesAsync(long id)
    {
        await using EasyEnglishDbContext db = database.CreateDbContext();
        return (await db.Cards.SingleAsync(c => c.ItemId == id)).Lapses;
    }

    private static NotebookEntry Entry(string sentence) => new(ItemKind.Word, "resilient", "kiên cường", null, new EntryContext(sentence, null, null));

    // Another popup saves the same term between this save's lookup and its insert, the moment the unique key guards.
    private sealed class RacingFactory(SqliteTestDatabase database) : IDbContextFactory<EasyEnglishDbContext>
    {
        private bool raced;

        public EasyEnglishDbContext CreateDbContext()
        {
            EasyEnglishDbContext db = database.CreateDbContext();
            db.SavingChanges += (_, _) =>
            {
                if (raced)
                {
                    return;
                }

                raced = true;
                using EasyEnglishDbContext other = database.CreateDbContext();
                NotebookItem item = new()
                {
                    Kind = ItemKind.Word,
                    Term = "resilient",
                    NormalizedTerm = NotebookLimits.TermKey("resilient"),
                    Meaning = "kiên cường",
                    Card = new ReviewCard(),
                };
                item.Card.Apply(CardMemory.New(Start));
                other.Items.Add(item);
                other.SaveChanges();
            };
            return db;
        }
    }
}