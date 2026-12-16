using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;
using EasyEnglish.Core.Tests.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Notebook;

[TestClass]
public sealed class NotebookServiceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 2, 8, 30, 0, TimeSpan.Zero);
    private static readonly string[] BothSentences = ["first sentence", "second sentence"];

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private NotebookService service = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Start);
        service = new NotebookService(database, new FixedReviewOptions(), clock);
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task SaveAsync_NewTerm_CreatesItemWithContext()
    {
        NotebookEntry entry = Entry(ItemKind.Phrase, "take off", "...sales took off after...", surfaceForm: "took off");

        SaveReceipt receipt = await service.SaveAsync(entry);

        Assert.AreEqual(SaveOutcome.Created, receipt.Outcome);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        NotebookItem item = await db.Items.Include(i => i.Contexts).SingleAsync();
        Assert.AreEqual(receipt.ItemId, item.Id);
        Assert.AreEqual(ItemKind.Phrase, item.Kind);
        Assert.AreEqual("take off", item.Term);
        Assert.AreEqual("take off", item.NormalizedTerm);
        Assert.AreEqual("tăng vọt", item.Meaning);
        Assert.AreEqual(Start, item.CreatedAt);
        ItemContext context = Assert.ContainsSingle(item.Contexts);
        Assert.AreEqual(receipt.ContextId, context.Id);
        Assert.AreEqual("...sales took off after...", context.Sentence);
        Assert.AreEqual("took off", context.SurfaceForm);
        Assert.AreEqual("Outlook", context.SourceApp);
        Assert.AreEqual(Start, context.CapturedAt);
    }

    [TestMethod]
    public async Task SaveAsync_SameTermDifferentCaseAndSpacing_MergesIntoExistingItem()
    {
        SaveReceipt first = await service.SaveAsync(Entry(ItemKind.Word, "Resilient", "first sentence"));
        clock.Advance(TimeSpan.FromDays(13));

        SaveReceipt second = await service.SaveAsync(Entry(ItemKind.Word, "  resilient ", "second sentence"));

        Assert.AreEqual(SaveOutcome.MergedIntoExisting, second.Outcome);
        Assert.AreEqual(first.ItemId, second.ItemId);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(1, await db.Items.CountAsync());
        List<string> sentences = await db.Contexts.OrderBy(c => c.Id).Select(c => c.Sentence).ToListAsync();
        CollectionAssert.AreEqual(BothSentences, sentences);
        ItemContext merged = await db.Contexts.SingleAsync(c => c.Id == second.ContextId);
        Assert.AreEqual(Start.AddDays(13), merged.CapturedAt);
    }

    [TestMethod]
    public async Task SaveAsync_SameTermDifferentKind_CreatesSeparateItems()
    {
        SaveReceipt word = await service.SaveAsync(Entry(ItemKind.Word, "off", "sentence"));

        SaveReceipt phrase = await service.SaveAsync(Entry(ItemKind.Phrase, "off", "sentence"));

        Assert.AreEqual(SaveOutcome.Created, phrase.Outcome);
        Assert.AreNotEqual(word.ItemId, phrase.ItemId);
    }

    [TestMethod]
    public async Task SaveAsync_WithoutContext_CreatesItemWithoutContext()
    {
        NotebookEntry entry = new(ItemKind.Tense, "Past perfect", "Quá khứ hoàn thành", null, null);

        SaveReceipt receipt = await service.SaveAsync(entry);

        Assert.AreEqual(SaveOutcome.Created, receipt.Outcome);
        Assert.IsNull(receipt.ContextId);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(0, await db.Contexts.CountAsync());
    }

    [TestMethod]
    public async Task SaveAsync_ExistingTermWithoutContext_MergesWithoutAddingContext()
    {
        await service.SaveAsync(Entry(ItemKind.Word, "resilient", "first sentence"));

        SaveReceipt second = await service.SaveAsync(new NotebookEntry(ItemKind.Word, "resilient", "kiên cường", null, null));

        Assert.AreEqual(SaveOutcome.MergedIntoExisting, second.Outcome);
        Assert.IsNull(second.ContextId);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(1, await db.Contexts.CountAsync());
    }

    [TestMethod]
    public async Task UndoAsync_CreatedReceipt_DeletesItemAndItsContexts()
    {
        SaveReceipt receipt = await service.SaveAsync(Entry(ItemKind.Word, "resilient", "sentence"));

        await service.UndoAsync(receipt);

        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(0, await db.Items.CountAsync());
        Assert.AreEqual(0, await db.Contexts.CountAsync());
    }

    [TestMethod]
    public async Task UndoAsync_MergedReceipt_RemovesOnlyTheAddedContext()
    {
        SaveReceipt first = await service.SaveAsync(Entry(ItemKind.Word, "resilient", "first sentence"));
        SaveReceipt merged = await service.SaveAsync(Entry(ItemKind.Word, "resilient", "second sentence"));

        await service.UndoAsync(merged);

        await using EasyEnglishDbContext db = database.CreateDbContext();
        NotebookItem item = await db.Items.Include(i => i.Contexts).SingleAsync();
        Assert.AreEqual(first.ItemId, item.Id);
        ItemContext remaining = Assert.ContainsSingle(item.Contexts);
        Assert.AreEqual("first sentence", remaining.Sentence);
    }

    [TestMethod]
    public async Task FindAsync_SavedTerm_ReturnsItemAndCreationTime()
    {
        SaveReceipt receipt = await service.SaveAsync(Entry(ItemKind.Phrase, "take off", "sentence"));

        ExistingItem? found = await service.FindAsync(ItemKind.Phrase, "Take  Off");

        Assert.IsNotNull(found);
        Assert.AreEqual(receipt.ItemId, found.Id);
        Assert.AreEqual(Start, found.CreatedAt);
    }

    [TestMethod]
    public async Task FindAsync_UnknownTerm_ReturnsNull()
    {
        await service.SaveAsync(Entry(ItemKind.Word, "resilient", "sentence"));

        ExistingItem? found = await service.FindAsync(ItemKind.Phrase, "resilient");

        Assert.IsNull(found);
    }

    [TestMethod]
    public async Task SaveAsync_NewTerm_StoresCreatedAtAsUnixMilliseconds()
    {
        SaveReceipt receipt = await service.SaveAsync(Entry(ItemKind.Word, "resilient", "sentence"));

        long stored = database.QueryScalar("SELECT CreatedAt FROM Items WHERE Id = $id", ("$id", receipt.ItemId));

        Assert.AreEqual(Start.ToUnixTimeMilliseconds(), stored);
    }

    [TestMethod]
    public void InsertWithUnknownKind_IsRejectedByCheckConstraint()
    {
        Assert.ThrowsExactly<Microsoft.Data.Sqlite.SqliteException>(() =>
            database.QueryScalar("INSERT INTO Items (Kind, Term, NormalizedTerm, Meaning) VALUES ('Idiom', 'x', 'x', 'x'); SELECT 1"));
    }

    private static NotebookEntry Entry(ItemKind kind, string term, string sentence, string? surfaceForm = null) =>
        new(kind, term, "tăng vọt", null, new EntryContext(sentence, surfaceForm, "Outlook"));
}