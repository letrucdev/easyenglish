using EasyEnglish.Core.Capture;
using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Review;

public enum WordOfTheDayStatus
{
    // A word or phrase is due for review.
    Due,

    // Nothing is due; a learned word or phrase is shown instead.
    Learned,

    // The notebook has items, but no learned word or phrase that may be shown.
    NothingToShow,

    EmptyNotebook,
}

public sealed record WordOfTheDayItem(long ItemId, string Term, ItemKind Kind, string Meaning);

// ShownAt: when Item was first shown, kept by the widget so the item changes after RotationInterval.
public sealed record WordOfTheDay(WordOfTheDayStatus Status, WordOfTheDayItem? Item, DateTimeOffset ShownAt);

// The item a widget shows, since when, and whether it was shown as due or as a learned item.
public sealed record ShownItem(long ItemId, DateTimeOffset ShownAt, WordOfTheDayStatus Status);

// The item on the word-of-the-day widget (D27, D123): the word or phrase overdue the longest, kept until it is reviewed
// or for RotationInterval, then the next one in order; a learned one when nothing is due. Never an item that met a
// private app (D87, D122).
public sealed class WordOfTheDayService(IDbContextFactory<EasyEnglishDbContext> contextFactory, TimeProvider clock)
{
    public static readonly TimeSpan RotationInterval = TimeSpan.FromHours(3);

    // Candidates are read in pages; the private rule compares process names in memory (ProcessRules).
    private const int PageSize = 50;

    public async Task<WordOfTheDay> PickAsync(ShownItem? shown, IReadOnlyCollection<string> privateApps, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(privateApps);
        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        if (!await db.Items.AnyAsync(cancellationToken))
        {
            return new WordOfTheDay(WordOfTheDayStatus.EmptyNotebook, null, now);
        }

        IQueryable<NotebookItem> learned = db.Items.Where(i => (i.Kind == ItemKind.Word || i.Kind == ItemKind.Phrase) && i.Card!.State != CardState.New);
        IQueryable<NotebookItem> due = learned.Where(i => i.Card!.Due <= now);
        Choice? choice = await ChooseAsync(due, WordOfTheDayStatus.Due, shown, now, privateApps, cancellationToken)
            ?? await ChooseAsync(learned, WordOfTheDayStatus.Learned, shown, now, privateApps, cancellationToken);
        if (choice is null)
        {
            return new WordOfTheDay(WordOfTheDayStatus.NothingToShow, null, now);
        }

        WordOfTheDayItem item = new(choice.Item.Id, choice.Item.Term, choice.Item.Kind, choice.Item.Meaning);
        return new WordOfTheDay(choice.Status, item, choice.Kept ? shown!.ShownAt : now);
    }

    // The item shown stays while it is still shown for the same reason (still due, or still a learned item shown while
    // nothing is due) and its time is not up. When its time is up, the next one after it in order is shown, from the
    // start again after the last. Otherwise the first in order.
    private static async Task<Choice?> ChooseAsync(
        IQueryable<NotebookItem> query,
        WordOfTheDayStatus status,
        ShownItem? shown,
        DateTimeOffset now,
        IReadOnlyCollection<string> privateApps,
        CancellationToken cancellationToken)
    {
        Candidate? first = await FirstShowableAsync(query, privateApps, cancellationToken);
        if (first is null)
        {
            return null;
        }

        if (shown is null || shown.Status != status)
        {
            return new Choice(first, status, Kept: false);
        }

        DateTimeOffset? shownDue = await query.Where(i => i.Id == shown.ItemId).Select(i => (DateTimeOffset?)i.Card!.Due).FirstOrDefaultAsync(cancellationToken);
        if (shownDue is not DateTimeOffset after)
        {
            // Reviewed, deleted or no longer showable for this reason.
            return new Choice(first, status, Kept: false);
        }

        if (now - shown.ShownAt < RotationInterval)
        {
            Candidate? kept = await FirstShowableAsync(query.Where(i => i.Id == shown.ItemId), privateApps, cancellationToken);
            return new Choice(kept ?? first, status, Kept: kept is not null);
        }

        long id = shown.ItemId;
        Candidate? next = await FirstShowableAsync(query.Where(i => i.Card!.Due > after || (i.Card.Due == after && i.Id > id)), privateApps, cancellationToken);
        return new Choice(next ?? first, status, Kept: false);
    }

    private static async Task<Candidate?> FirstShowableAsync(IQueryable<NotebookItem> query, IReadOnlyCollection<string> privateApps, CancellationToken cancellationToken)
    {
        IQueryable<Candidate> ordered = query
            .OrderBy(i => i.Card!.Due)
            .ThenBy(i => i.Id)
            .Select(i => new Candidate(i.Id, i.Term, i.Kind, i.Meaning, i.Contexts.Select(c => c.SourceApp).ToList()));
        for (int skip = 0; ; skip += PageSize)
        {
            List<Candidate> page = await ordered.Skip(skip).Take(PageSize).ToListAsync(cancellationToken);
            Candidate? showable = page.FirstOrDefault(c => !ProcessRules.AnyFromPrivateApp(c.SourceApps, privateApps));
            if (showable is not null || page.Count < PageSize)
            {
                return showable;
            }
        }
    }

    private sealed record Candidate(long Id, string Term, ItemKind Kind, string Meaning, List<string?> SourceApps);

    private sealed record Choice(Candidate Item, WordOfTheDayStatus Status, bool Kept);
}