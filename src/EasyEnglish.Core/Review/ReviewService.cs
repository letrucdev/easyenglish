using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Reminders;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Review;

public sealed record ReviewCounts(int Due, int New)
{
    public int Total => Due + New;
}

// AskAgain: the card is due again within the learn-ahead time, so the session asks it once more.
public sealed record AnswerResult(ReviewQuestion? AskAgain);

public sealed class ReviewService(
    IDbContextFactory<EasyEnglishDbContext> contextFactory,
    IReviewOptionsSource options,
    TimeProvider clock)
{
    // A card due again within this time (a learning step) comes back in the same session, as in Anki.
    public static readonly TimeSpan LearnAhead = TimeSpan.FromMinutes(20);

    public async Task<ReviewCounts> GetCountsAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        int due = await db.Items.WithDueCard(now).CountAsync(cancellationToken);
        int newCards = await db.Cards.CountAsync(c => c.State == CardState.New, cancellationToken);
        int newAllowed = await RemainingNewTodayAsync(db, cancellationToken);
        return new ReviewCounts(due, Math.Min(newCards, newAllowed));
    }

    // Reminders only need to know whether anything is due (D63).
    public async Task<bool> HasDueAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Items.WithDueCard(now).AnyAsync(cancellationToken);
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

        AudioQuestions audio = options.Current.Audio;
        return due.Concat(fresh).Select(item => ToQuestion(item, audio)).ToList();
    }

    // D66: a reminder asks due reviews only (new items are first shown in the app), the most overdue first, and at
    // most MaxNotificationReviews of them; null once that many were answered or nothing is due.
    public async Task<ReviewQuestion?> GetNotificationQuestionAsync(int answered, CancellationToken cancellationToken = default)
    {
        if (answered >= ReminderPlan.MaxNotificationReviews)
        {
            return null;
        }

        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? item = await DueItems(db).FirstOrDefaultAsync(cancellationToken);
        return item is null ? null : ToQuestion(item, AudioQuestions.None);
    }

    // The question still asked for an item, or null when it was deleted, reviewed meanwhile or now asks another type,
    // so a notification button never rates a card twice.
    public async Task<ReviewQuestion?> GetDueQuestionAsync(long itemId, QuestionType type, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? item = await DueItems(db).SingleOrDefaultAsync(i => i.Id == itemId, cancellationToken);
        ReviewQuestion? question = item is null ? null : ToQuestion(item, AudioQuestions.None);
        return question?.Type == type ? question : null;
    }

    // D64: a reminder answered in the app or in a notification is not repeated.
    public async Task<bool> HasReviewedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.ReviewLogs.AnyAsync(l => l.ReviewedAt >= since && l.QuestionType != QuestionType.Lookup, cancellationToken);
    }

    // Null when the item was deleted meanwhile, or when the card was already answered since the question was built
    // (expectedReps is ReviewQuestion.Reps): a second click or the app and a notification together rate once (D89).
    public async Task<AnswerResult?> AnswerAsync(long itemId, ReviewRating rating, QuestionType questionType, int expectedReps, CancellationToken cancellationToken = default)
    {
        if (questionType == QuestionType.Lookup)
        {
            throw new ArgumentException("A lookup is recorded by NotebookService when an item is saved again.", nameof(questionType));
        }

        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? item = await db.Items
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(i => i.Id == itemId, cancellationToken);
        if (item?.Card is not ReviewCard card || card.Reps != expectedReps)
        {
            return null;
        }

        ReviewLog log = CardUpdater.Apply(card, rating, questionType, now, options.Current.CreateScheduler());
        db.ReviewLogs.Add(log);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another answer or a lookup changed the card after it was read here; that one counts.
            return null;
        }

        ReviewQuestion? again = card.Due <= now + LearnAhead ? ToQuestion(item, options.Current.Audio) : null;
        return new AnswerResult(again);
    }

    // When each rating would bring the card back, for the labels under the rating buttons (without fuzz).
    public IReadOnlyDictionary<ReviewRating, TimeSpan> PreviewIntervals(CardMemory card)
    {
        ArgumentNullException.ThrowIfNull(card);
        DateTimeOffset now = clock.GetUtcNow();
        ReviewScheduler preview = new(options.Current.DesiredRetention, enableFuzzing: false);
        return Enum.GetValues<ReviewRating>().ToDictionary(r => r, r => preview.Review(card, r, now).Due - now);
    }

    private IQueryable<NotebookItem> DueItems(EasyEnglishDbContext db)
    {
        DateTimeOffset now = clock.GetUtcNow();
        return db.Items
            .AsNoTracking()
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .WithDueCard(now)
            .OrderBy(i => i.Card!.Due)
            .AsSplitQuery();
    }

    // Notifications cannot play or record sound, so they ask with AudioQuestions.None (D115).
    private static ReviewQuestion ToQuestion(NotebookItem item, AudioQuestions audio) =>
        QuestionPicker.Build(item, item.Card!, MemoryHooks.Latest(item), audio);

    private async Task<int> RemainingNewTodayAsync(EasyEnglishDbContext db, CancellationToken cancellationToken)
    {
        DateTimeOffset dayStart = LocalCalendar.StartOfDay(clock.GetUtcNow(), clock.LocalTimeZone);
        int introducedToday = await db.ReviewLogs.CountFirstAnsweredAsync(dayStart, cancellationToken);
        return Math.Max(0, options.Current.NewItemsPerDay - introducedToday);
    }

}