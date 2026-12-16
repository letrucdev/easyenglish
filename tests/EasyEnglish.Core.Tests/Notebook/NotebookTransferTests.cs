using System.Text;

using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Notebook;

[TestClass]
public sealed class NotebookTransferTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 2, 8, 30, 0, TimeSpan.Zero);
    private static readonly string[] BothSentences = ["shared sentence", "new sentence"];

    private readonly FakeTimeProvider clock = new(Start);
    private SqliteTestDatabase source = null!;
    private SqliteTestDatabase target = null!;

    [TestInitialize]
    public void Initialize()
    {
        source = new SqliteTestDatabase();
        target = new SqliteTestDatabase();
    }

    public void Dispose()
    {
        source.Dispose();
        target.Dispose();
    }

    [TestMethod]
    public async Task ExportThenImport_IntoEmptyNotebook_KeepsItemsContextsCardsAndHistory()
    {
        NotebookService notebook = Notebook(source);
        SaveReceipt word = await notebook.SaveAsync(new NotebookEntry(ItemKind.Phrase, "take off", "cất cánh", "{}", new EntryContext("The plane took off.", "took off", "Edge")));
        await notebook.SaveAsync(new NotebookEntry(ItemKind.Tense, "Past perfect", "Quá khứ hoàn thành", null, null));
        await new ReviewService(source, Options, clock) { EnableFuzzing = false }.AnswerAsync(word.ItemId, ReviewRating.Easy, QuestionType.Meaning);

        using MemoryStream file = new();
        Assert.AreEqual(2, await new NotebookTransfer(source, clock).ExportAsync(file));
        file.Position = 0;
        ImportSummary summary = await new NotebookTransfer(target, clock).ImportAsync(file);

        Assert.AreEqual(new ImportSummary(2, 0), summary);
        await using EasyEnglishDbContext db = target.CreateDbContext();
        NotebookItem imported = await db.Items.Include(i => i.Contexts).Include(i => i.Card).SingleAsync(i => i.Kind == ItemKind.Phrase);
        Assert.AreEqual("take off", imported.Term);
        Assert.AreEqual("{}", imported.ExplanationJson);
        Assert.AreEqual(Start, imported.CreatedAt);
        ItemContext context = Assert.ContainsSingle(imported.Contexts);
        Assert.AreEqual("took off", context.SurfaceForm);
        Assert.AreEqual("Edge", context.SourceApp);
        Assert.AreEqual(CardState.Review, imported.Card!.State);
        Assert.AreEqual(1, imported.Card.Reps);
        Assert.AreEqual(1, await db.ReviewLogs.CountAsync(l => l.ItemId == imported.Id));
        Assert.AreEqual(CardState.New, (await db.Cards.SingleAsync(c => c.ItemId != imported.Id)).State);
    }

    [TestMethod]
    public async Task Import_ItemAlreadyInNotebook_AddsOnlyMissingContextsAndKeepsTheCard()
    {
        await Notebook(source).SaveAsync(Entry("shared sentence"));
        await Notebook(source).SaveAsync(Entry("new sentence"));
        SaveReceipt existing = await Notebook(target).SaveAsync(Entry("shared sentence"));
        await new ReviewService(target, Options, clock) { EnableFuzzing = false }.AnswerAsync(existing.ItemId, ReviewRating.Easy, QuestionType.Meaning);

        using MemoryStream file = new();
        await new NotebookTransfer(source, clock).ExportAsync(file);
        file.Position = 0;
        ImportSummary summary = await new NotebookTransfer(target, clock).ImportAsync(file);

        Assert.AreEqual(new ImportSummary(0, 1), summary);
        await using EasyEnglishDbContext db = target.CreateDbContext();
        CollectionAssert.AreEquivalent(BothSentences, await db.Contexts.Select(c => c.Sentence).ToListAsync());
        Assert.AreEqual(CardState.Review, (await db.Cards.SingleAsync()).State);
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("{\"format\":\"something-else\",\"version\":1,\"items\":[]}")]
    [DataRow("{\"format\":\"easyenglish-notebook\",\"version\":99,\"items\":[]}")]
    public async Task Import_NotAnExportFile_IsRejectedWithoutChanges(string content)
    {
        using MemoryStream file = new(Encoding.UTF8.GetBytes(content));

        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => new NotebookTransfer(target, clock).ImportAsync(file));

        await using EasyEnglishDbContext db = target.CreateDbContext();
        Assert.AreEqual(0, await db.Items.CountAsync());
    }

    private static FixedReviewOptions Options { get; } = new(ReviewOptions.Default);

    private NotebookService Notebook(SqliteTestDatabase database) => new(database, Options, clock) { EnableFuzzing = false };

    private static NotebookEntry Entry(string sentence) => new(ItemKind.Word, "resilient", "kiên cường", null, new EntryContext(sentence, null, null));
}