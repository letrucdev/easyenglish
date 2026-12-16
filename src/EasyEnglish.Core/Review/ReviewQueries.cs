using EasyEnglish.Core.Notebook;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Review;

// Query rules shared by the review queue, reminders and the weekly report; the two "due" forms must change together.
internal static class ReviewQueries
{
    public static IQueryable<ReviewCard> Due(this IQueryable<ReviewCard> cards, DateTimeOffset now) =>
        cards.Where(c => c.State != CardState.New && c.Due <= now);

    public static IQueryable<NotebookItem> WithDueCard(this IQueryable<NotebookItem> items, DateTimeOffset now) =>
        items.Where(i => i.Card!.State != CardState.New && i.Card.Due <= now);

    // D54, D67: an item is learned (introduced) when it is first answered.
    public static Task<int> CountFirstAnsweredAsync(this IQueryable<ReviewLog> logs, DateTimeOffset from, CancellationToken cancellationToken) =>
        logs.Where(l => l.StateBefore == CardState.New && l.ReviewedAt >= from).Select(l => l.ItemId).Distinct().CountAsync(cancellationToken);
}