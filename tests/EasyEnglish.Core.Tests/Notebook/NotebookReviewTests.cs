using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;
using EasyEnglish.Core.Tests.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Notebook;

// Phase 2 behaviour of the notebook: cards, lapses on duplicate saves (D11), browsing, editing and deleting.
[TestClass]
public sealed class NotebookReviewTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 2, 8, 30, 0, TimeSpan.Zero);
    private static readonly string[] NewestFirst = ["Past perfect", "take off", "resilient"];

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private NotebookService notebook = null!;
    private ReviewService review = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Start);
        FixedReviewOptions options = new();
        notebook = new NotebookService(database, options, clock);
        review = new ReviewService(database, options, clock);
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task SaveAsync_NewTerm_CreatesANewCardDueNow()
    {
        SaveReceipt receipt = await SaveAsync("resilient", "first");

        await using EasyEnglishDbContext db = database.CreateDbContext();
        ReviewCard card = await db.Cards.SingleAsync();
        Assert.AreEqual(receipt.ItemId, card.ItemId);
        Assert.AreEqual(CardState.New, card.State);
        Assert.AreEqual(Start, card.Due);
    }

    [TestMethod]
    public async Task SaveAsync_DuplicateOfLearnedItem_CountsALapseAndBringsItBack()
    {
        SaveReceipt first = await SaveAsync("resilient", "first");
        await review.AnswerAsync(first.ItemId, ReviewRating.Easy, QuestionType.Meaning, database.Reps(first.ItemId));
        clock.Advance(TimeSpan.FromDays(2));

        SaveReceipt merged = await SaveAsync("resilient", "second");

        Assert.IsNotNull(merged.CardBefore);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        ReviewCard card = await db.Cards.SingleAsync();
        Assert.AreEqual(1, card.Lapses);
        Assert.AreEqual(CardState.Relearning, card.State);
        Assert.IsLessThanOrEqualTo(clock.GetUtcNow().AddMinutes(10), card.Due);
        ReviewLog lookup = await db.ReviewLogs.SingleAsync(l => l.QuestionType == QuestionType.Lookup);
        Assert.AreEqual(merged.LookupLogId, lookup.Id);
        Assert.AreEqual(ReviewRating.Again, lookup.Rating);
    }

    [TestMethod]
    public async Task SaveAsync_DuplicateOfNewItem_LeavesTheCardNew()
    {
        await SaveAsync("resilient", "first");

        SaveReceipt merged = await SaveAsync("resilient", "second");

        Assert.IsNull(merged.CardBefore);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(CardState.New, (await db.Cards.SingleAsync()).State);
        Assert.AreEqual(0, await db.ReviewLogs.CountAsync());
    }

    [TestMethod]
    public async Task UndoAsync_MergeThatLapsed_RestoresTheCardAndRemovesTheLookup()
    {
        SaveReceipt first = await SaveAsync("resilient", "first");
        await review.AnswerAsync(first.ItemId, ReviewRating.Easy, QuestionType.Meaning, database.Reps(first.ItemId));
        CardSnapshot learned;
        await using (EasyEnglishDbContext db = database.CreateDbContext())
        {
            learned = (await db.Cards.SingleAsync()).Snapshot();
        }

        SaveReceipt merged = await SaveAsync("resilient", "second");
        await notebook.UndoAsync(merged);

        await using EasyEnglishDbContext after = database.CreateDbContext();
        Assert.AreEqual(learned, (await after.Cards.SingleAsync()).Snapshot());
        Assert.AreEqual(0, await after.ReviewLogs.CountAsync(l => l.QuestionType == QuestionType.Lookup));
        Assert.AreEqual(1, await after.Contexts.CountAsync());
    }

    [TestMethod]
    public async Task DeleteAsync_Item_RemovesItsContextsCardAndHistory()
    {
        SaveReceipt receipt = await SaveAsync("resilient", "first");
        await review.AnswerAsync(receipt.ItemId, ReviewRating.Good, QuestionType.Meaning, database.Reps(receipt.ItemId));

        Assert.IsTrue(await notebook.DeleteAsync(receipt.ItemId));

        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(0, await db.Items.CountAsync());
        Assert.AreEqual(0, await db.Contexts.CountAsync());
        Assert.AreEqual(0, await db.Cards.CountAsync());
        Assert.AreEqual(0, await db.ReviewLogs.CountAsync());
    }

    [TestMethod]
    public async Task ListAsync_SearchKindAndLeechFilters_NarrowTheList()
    {
        await SaveAsync("resilient", "a", meaning: "kiên cường");
        clock.Advance(TimeSpan.FromSeconds(1));
        await notebook.SaveAsync(new NotebookEntry(ItemKind.Phrase, "take off", "cất cánh", null, null));
        clock.Advance(TimeSpan.FromSeconds(1));
        await notebook.SaveAsync(new NotebookEntry(ItemKind.Tense, "Past perfect", "Quá khứ hoàn thành", null, null));

        IReadOnlyList<NotebookRow> all = await notebook.ListAsync(new NotebookQuery());
        IReadOnlyList<NotebookRow> byTerm = await notebook.ListAsync(new NotebookQuery("TAKE"));
        IReadOnlyList<NotebookRow> byMeaning = await notebook.ListAsync(new NotebookQuery("cường"));
        IReadOnlyList<NotebookRow> byKind = await notebook.ListAsync(new NotebookQuery(Kind: ItemKind.Tense));
        IReadOnlyList<NotebookRow> leeches = await notebook.ListAsync(new NotebookQuery(OnlyLeeches: true));

        CollectionAssert.AreEqual(NewestFirst, all.Select(r => r.Term).ToArray());
        Assert.AreEqual("take off", Assert.ContainsSingle(byTerm).Term);
        Assert.AreEqual("resilient", Assert.ContainsSingle(byMeaning).Term);
        Assert.AreEqual("Past perfect", Assert.ContainsSingle(byKind).Term);
        Assert.IsEmpty(leeches);
    }

    [TestMethod]
    public async Task ListAsync_SearchWithLikeWildcards_MatchesThemLiterally()
    {
        await SaveAsync("resilient", "a", meaning: "kiên cường");

        Assert.IsEmpty(await notebook.ListAsync(new NotebookQuery("%")));
    }

    [TestMethod]
    public async Task UpdateMeaningAsync_ChangesTheMeaning()
    {
        SaveReceipt receipt = await SaveAsync("resilient", "a");

        Assert.IsTrue(await notebook.UpdateMeaningAsync(receipt.ItemId, "  bền bỉ  "));

        NotebookDetail? detail = await notebook.GetAsync(receipt.ItemId);
        Assert.AreEqual("bền bỉ", detail!.Meaning);
    }

    [TestMethod]
    public async Task UpdateMeaningAsync_Empty_IsRejected()
    {
        SaveReceipt receipt = await SaveAsync("resilient", "a");

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => notebook.UpdateMeaningAsync(receipt.ItemId, " "));
    }

    [TestMethod]
    public async Task SaveMemoryHookAsync_NewHook_IsShownInsteadOfTheFirstOne()
    {
        SaveReceipt receipt = await SaveAsync("resilient", "a");
        MemoryHook hook = new("re + silient: bật lại như lò xo", [new HookExample("She is resilient.", "Cô ấy kiên cường.")]);

        await notebook.SaveMemoryHookAsync(receipt.ItemId, hook);

        NotebookDetail? detail = await notebook.GetAsync(receipt.ItemId);
        Assert.AreEqual(hook.Hook, detail!.MemoryHook);
        Assert.AreEqual("She is resilient.", Assert.ContainsSingle(detail.HookExamples).English);
    }

    private Task<SaveReceipt> SaveAsync(string term, string sentence, string meaning = "nghĩa") =>
        notebook.SaveAsync(new NotebookEntry(ItemKind.Word, term, meaning, null, new EntryContext($"{sentence} {term}.", null, null)));
}