using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class WordOfTheDayServiceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 18, 8, 0, 0, TimeSpan.Zero);
    private static readonly string[] NoPrivateApps = [];
    private static readonly string[] PrivateMail = ["Outlook"];

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private NotebookService notebook = null!;
    private WordOfTheDayService service = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Start);
        notebook = new NotebookService(database, new FixedReviewOptions(), clock);
        service = new WordOfTheDayService(database, clock);
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task PickAsync_EmptyNotebook_SaysSo()
    {
        WordOfTheDay result = await service.PickAsync(null, NoPrivateApps);

        Assert.AreEqual(WordOfTheDayStatus.EmptyNotebook, result.Status);
        Assert.IsNull(result.Item);
    }

    [TestMethod]
    public async Task PickAsync_SeveralDue_ShowsTheWordOverdueTheLongest()
    {
        await LearnedAsync("resilient", TimeSpan.FromDays(-1));
        long oldest = await LearnedAsync("take off", TimeSpan.FromDays(-3), ItemKind.Phrase);
        await LearnedAsync("Past perfect", TimeSpan.FromDays(-9), ItemKind.Tense);

        WordOfTheDay result = await service.PickAsync(null, NoPrivateApps);

        Assert.AreEqual(WordOfTheDayStatus.Due, result.Status);
        Assert.AreEqual(oldest, result.Item!.ItemId);
        Assert.AreEqual(Start, result.ShownAt);
    }

    [TestMethod]
    public async Task PickAsync_ShownItemStillDueWithinThreeHours_KeepsItAndItsTime()
    {
        long shown = await LearnedAsync("resilient", TimeSpan.FromDays(-1));
        await LearnedAsync("take off", TimeSpan.FromDays(-3), ItemKind.Phrase);
        DateTimeOffset shownAt = Start.AddHours(-2);

        WordOfTheDay result = await service.PickAsync(new ShownItem(shown, shownAt, WordOfTheDayStatus.Due), NoPrivateApps);

        Assert.AreEqual(shown, result.Item!.ItemId);
        Assert.AreEqual(shownAt, result.ShownAt);
    }

    [TestMethod]
    public async Task PickAsync_ShownItemAfterThreeHours_MovesToAnotherDueItem()
    {
        long shown = await LearnedAsync("take off", TimeSpan.FromDays(-3), ItemKind.Phrase);
        long other = await LearnedAsync("resilient", TimeSpan.FromDays(-1));

        WordOfTheDay result = await service.PickAsync(new ShownItem(shown, Start - WordOfTheDayService.RotationInterval, WordOfTheDayStatus.Due), NoPrivateApps);

        Assert.AreEqual(other, result.Item!.ItemId);
        Assert.AreEqual(Start, result.ShownAt);
    }

    [TestMethod]
    public async Task PickAsync_OnlyDueItemAfterThreeHours_ShowsItAgainFromNow()
    {
        long shown = await LearnedAsync("resilient", TimeSpan.FromDays(-1));

        WordOfTheDay result = await service.PickAsync(new ShownItem(shown, Start.AddHours(-4), WordOfTheDayStatus.Due), NoPrivateApps);

        Assert.AreEqual(shown, result.Item!.ItemId);
        Assert.AreEqual(Start, result.ShownAt);
    }

    [TestMethod]
    public async Task PickAsync_ShownItemReviewed_MovesToTheNextDueItem()
    {
        long reviewed = await LearnedAsync("take off", TimeSpan.FromDays(4), ItemKind.Phrase);
        long next = await LearnedAsync("resilient", TimeSpan.FromDays(-1));

        WordOfTheDay result = await service.PickAsync(new ShownItem(reviewed, Start.AddMinutes(-5), WordOfTheDayStatus.Due), NoPrivateApps);

        Assert.AreEqual(next, result.Item!.ItemId);
    }

    [TestMethod]
    public async Task PickAsync_NothingDue_ShowsTheLearnedWordDueSoonest()
    {
        await LearnedAsync("resilient", TimeSpan.FromDays(5));
        long soonest = await LearnedAsync("take off", TimeSpan.FromDays(2), ItemKind.Phrase);

        WordOfTheDay result = await service.PickAsync(null, NoPrivateApps);

        Assert.AreEqual(WordOfTheDayStatus.Learned, result.Status);
        Assert.AreEqual(soonest, result.Item!.ItemId);
    }

    [TestMethod]
    public async Task PickAsync_OnlyDueItemReviewed_ShowsTheLearnedWordDueSoonestInstead()
    {
        long reviewed = await LearnedAsync("take off", TimeSpan.FromDays(9), ItemKind.Phrase);
        long soonest = await LearnedAsync("resilient", TimeSpan.FromDays(2));

        WordOfTheDay result = await service.PickAsync(new ShownItem(reviewed, Start.AddMinutes(-5), WordOfTheDayStatus.Due), NoPrivateApps);

        Assert.AreEqual(WordOfTheDayStatus.Learned, result.Status);
        Assert.AreEqual(soonest, result.Item!.ItemId);
        Assert.AreEqual(Start, result.ShownAt);
    }

    [TestMethod]
    public async Task PickAsync_EveryThreeHours_GoesThroughEveryDueItemInOrder()
    {
        long a = await LearnedAsync("abandon", TimeSpan.FromDays(-3));
        long b = await LearnedAsync("brisk", TimeSpan.FromDays(-2));
        long c = await LearnedAsync("candid", TimeSpan.FromDays(-1));
        List<long> shownIds = [];
        ShownItem? shown = null;

        for (int turn = 0; turn < 4; turn++)
        {
            WordOfTheDay result = await service.PickAsync(shown, NoPrivateApps);
            shownIds.Add(result.Item!.ItemId);
            shown = new ShownItem(result.Item.ItemId, result.ShownAt, result.Status);
            clock.Advance(WordOfTheDayService.RotationInterval);
        }

        CollectionAssert.AreEqual(new[] { a, b, c, a }, shownIds);
    }

    [TestMethod]
    public async Task PickAsync_ItemMetInAPrivateApp_IsNeverShown()
    {
        await LearnedAsync("confidential", TimeSpan.FromDays(-5), sourceApp: "OUTLOOK.EXE");
        long shown = await LearnedAsync("resilient", TimeSpan.FromDays(-1));

        WordOfTheDay result = await service.PickAsync(null, PrivateMail);

        Assert.AreEqual(shown, result.Item!.ItemId);
    }

    [TestMethod]
    public async Task PickAsync_OnlyNewOrPrivateItems_HasNothingToShow()
    {
        await notebook.SaveAsync(new NotebookEntry(ItemKind.Word, "brand-new", "mới", null, null));
        await LearnedAsync("confidential", TimeSpan.FromDays(-5), sourceApp: "Outlook");

        WordOfTheDay result = await service.PickAsync(null, PrivateMail);

        Assert.AreEqual(WordOfTheDayStatus.NothingToShow, result.Status);
        Assert.IsNull(result.Item);
    }

    // A learned item whose card falls due at Start + dueIn.
    private async Task<long> LearnedAsync(string term, TimeSpan dueIn, ItemKind kind = ItemKind.Word, string? sourceApp = "msedge")
    {
        SaveReceipt receipt = await notebook.SaveAsync(new NotebookEntry(kind, term, "nghĩa", null, new EntryContext($"I met {term} today.", null, sourceApp)));
        await using EasyEnglishDbContext db = database.CreateDbContext();
        await db.Cards.Where(c => c.ItemId == receipt.ItemId).ExecuteUpdateAsync(s => s
            .SetProperty(c => c.State, CardState.Review)
            .SetProperty(c => c.Step, (int?)null)
            .SetProperty(c => c.Due, Start + dueIn));
        return receipt.ItemId;
    }
}