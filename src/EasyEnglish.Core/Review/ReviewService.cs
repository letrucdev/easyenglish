using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Review;

public sealed record ReviewCounts(int Due, int New)
{
    public int Total => Due + New;
}

public sealed record AnswerResult(CardMemory Card, bool IsLapse, bool BecameLeech, ReviewQuestion? AskAgain);

public sealed class ReviewService(
    IDbContextFactory<EasyEnglishDbContext> contextFactory,
    IReviewOptionsSource options,
    TimeProvider clock)
{
    // A card due again within this time (a learning step) comes back in the same session, as in Anki.
    public static readonly TimeSpan LearnAhead = TimeSpan.FromMinutes(20);

    public bool EnableFuzzing { get; init; } = true;

    public async Task<ReviewCounts> GetCountsAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        int due = await db.Cards.CountAsync(c => c.State != CardState.New && c.Due <= now, cancellationToken);
        int newCards = await db.Cards.CountAsync(c => c.State == CardState.New, cancellationToken);
        int newAllowed = await RemainingNewTodayAsync(db, cancellationToken);
        return new ReviewCounts(due, Math.Min(newCards, newAllowed));
    }

    // When the next card becomes due, for the "nothing to review" message.
    public async Task<DateTimeOffset?> GetNextDueAsync(CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Cards
            .Where(c => c.State != CardState.New)
            .OrderBy(c => c.Due)
            .Select(c => (DateTimeOffset?)c.Due)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Due cards first (most overdue first), then new items in the order they were saved, up to the daily limit.
    public async Task<IReadOnlyList<ReviewQuestion>> BuildQueueAsync(CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        List<NotebookItem> due = await DueItems(db).ToListAsync(cancellationToken);

        int newAllowed = await RemainingNewTodayAsync(db, cancellationToken);
        List<NotebookItem> fresh = newAllowed == 0 ? [] : await db.Items
            .AsNoTracking()
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .Where(i => i.Card!.State == CardState.New)
            .OrderBy(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Take(newAllowed)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return due.Concat(fresh).Select(ToQuestion).ToList();
    }

    // D66: notifications ask due reviews only, most overdue first; new items are first shown in the app.
    public async Task<IReadOnlyList<ReviewQuestion>> GetDueQuestionsAsync(int max, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        List<NotebookItem> due = await DueItems(db).Take(max).ToListAsync(cancellationToken);
        return due.Select(ToQuestion).ToList();
    }

    // The question of one item as it stands now, or null when the item was deleted.
    public async Task<ReviewQuestion?> GetQuestionAsync(long itemId, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? item = await db.Items
            .AsNoTracking()
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(i => i.Id == itemId, cancellationToken);
        return item?.Card is null ? null : ToQuestion(item);
    }

    // D64: a reminder answered in the app or in a notification is not repeated.
    public async Task<bool> HasReviewedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.ReviewLogs.AnyAsync(l => l.ReviewedAt >= since && l.QuestionType != QuestionType.Lookup, cancellationToken);
    }

    public async Task<AnswerResult> AnswerAsync(long itemId, ReviewRating rating, QuestionType questionType, CancellationToken cancellationToken = default)
    {
        if (questionType == QuestionType.Lookup)
        {
            throw new ArgumentException("A lookup is recorded by NotebookService when an item is saved again.", nameof(questionType));
        }

        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem item = await db.Items
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .AsSplitQuery()
            .SingleAsync(i => i.Id == itemId, cancellationToken);
        ReviewCard card = item.Card ?? throw new InvalidOperationException($"Item {itemId} has no review card.");

        CardUpdate update = CardUpdater.Apply(card, rating, questionType, now, Scheduler());
        db.ReviewLogs.Add(update.Log);
        await db.SaveChangesAsync(cancellationToken);

        ReviewQuestion? again = card.Due <= now + LearnAhead ? ToQuestion(item) : null;
        return new AnswerResult(card.Memory, update.IsLapse, update.BecameLeech, again);
    }

    // When each rating would bring the card back, for the labels under the rating buttons (without fuzz).
    public IReadOnlyDictionary<ReviewRating, TimeSpan> PreviewIntervals(CardMemory card)
    {
        ArgumentNullException.ThrowIfNull(card);
        DateTimeOffset now = clock.GetUtcNow();
        ReviewScheduler preview = new(options.Current.DesiredRetention, enableFuzzing: false);
        return Enum.GetValues<ReviewRating>().ToDictionary(r => r, r => preview.Review(card, r, now).Due - now);
    }

    internal ReviewScheduler Scheduler() => new(options.Current.Clamp().DesiredRetention, EnableFuzzing);

    private IQueryable<NotebookItem> DueItems(EasyEnglishDbContext db)
    {
        DateTimeOffset now = clock.GetUtcNow();
        return db.Items
            .AsNoTracking()
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .Where(i => i.Card!.State != CardState.New && i.Card.Due <= now)
            .OrderBy(i => i.Card!.Due)
            .AsSplitQuery();
    }

    private static ReviewQuestion ToQuestion(NotebookItem item) =>
        QuestionPicker.Build(item, item.Card!, MemoryHooks.Latest(item));

    private async Task<int> RemainingNewTodayAsync(EasyEnglishDbContext db, CancellationToken cancellationToken)
    {
        DateTimeOffset dayStart = LocalDayStart();
        int introducedToday = await db.ReviewLogs
            .Where(l => l.StateBefore == CardState.New && l.ReviewedAt >= dayStart)
            .Select(l => l.ItemId)
            .Distinct()
            .CountAsync(cancellationToken);
        return Math.Max(0, options.Current.Clamp().NewItemsPerDay - introducedToday);
    }

    private DateTimeOffset LocalDayStart()
    {
        DateTimeOffset local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), clock.LocalTimeZone);
        DateTime midnight = local.Date;
        return new DateTimeOffset(midnight, clock.LocalTimeZone.GetUtcOffset(midnight));
    }
}