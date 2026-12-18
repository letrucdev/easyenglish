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

public sealed record ShownItem(long ItemId, DateTimeOffset ShownAt);

// The item on the word-of-the-day widget (D27, D121): the word or phrase overdue the longest, kept until it is reviewed
// or for RotationInterval; a learned one when nothing is due. Never an item that met a private app (D87, D122).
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

        bool rotate = shown is not null && now - shown.ShownAt >= RotationInterval;
        long? skipped = rotate ? shown!.ItemId : null;
        IQueryable<NotebookItem> learned = db.Items.Where(i => (i.Kind == ItemKind.Word || i.Kind == ItemKind.Phrase) && i.Card!.State != CardState.New);

        Candidate? due = await FirstShowableAsync(learned.Where(i => i.Card!.Due <= now), privateApps, cancellationToken);
        if (due is not null)
        {
            return Show(WordOfTheDayStatus.Due, await KeepOrNextAsync(due, learned.Where(i => i.Card!.Due <= now), shown, skipped, privateApps, cancellationToken), shown, now);
        }

        Candidate? next = await FirstShowableAsync(learned, privateApps, cancellationToken);
        return next is null
            ? new WordOfTheDay(WordOfTheDayStatus.NothingToShow, null, now)
            : Show(WordOfTheDayStatus.Learned, await KeepOrNextAsync(next, learned, shown, skipped, privateApps, cancellationToken), shown, now);
    }

    private static WordOfTheDay Show(WordOfTheDayStatus status, Candidate candidate, ShownItem? shown, DateTimeOffset now)
    {
        DateTimeOffset shownAt = shown?.ItemId == candidate.Id && now - shown.ShownAt < RotationInterval ? shown.ShownAt : now;
        return new WordOfTheDay(status, new WordOfTheDayItem(candidate.Id, candidate.Term, candidate.Kind, candidate.Meaning), shownAt);
    }

    // The item already shown stays while it still qualifies and its time is not up; after that the next one in order
    // is shown, or the same one again when it is the only one.
    private static async Task<Candidate> KeepOrNextAsync(
        Candidate first,
        IQueryable<NotebookItem> query,
        ShownItem? shown,
        long? skipped,
        IReadOnlyCollection<string> privateApps,
        CancellationToken cancellationToken)
    {
        if (shown is not null && skipped is null)
        {
            Candidate? kept = await FirstShowableAsync(query.Where(i => i.Id == shown.ItemId), privateApps, cancellationToken);
            if (kept is not null)
            {
                return kept;
            }
        }

        if (skipped is long id && first.Id == id)
        {
            return await FirstShowableAsync(query.Where(i => i.Id != id), privateApps, cancellationToken) ?? first;
        }

        return first;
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
}