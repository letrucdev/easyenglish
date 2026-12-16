using EasyEnglish.Core.Data;
using EasyEnglish.Core.Reminders;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Review;

// Retention is null when no card in the Review state was answered this week.
public sealed record WeeklyReport(
    DateOnly WeekStart,
    int ItemsLearned,
    int Reviews,
    double? Retention,
    int DaysStudied,
    IReadOnlyList<string> MostForgotten)
{
    public bool HasActivity => Reviews > 0;
}

// The numbers of one ISO week, Monday to Sunday in local time (D67).
public sealed class WeeklyReportService(IDbContextFactory<EasyEnglishDbContext> contextFactory, TimeProvider clock)
{
    public const int MostForgottenCount = 3;
    private const int DaysPerWeek = 7;

    public DateOnly CurrentWeekStart() =>
        LocalCalendar.WeekStart(LocalCalendar.LocalDate(clock.GetUtcNow(), clock.LocalTimeZone));

    public async Task<WeeklyReport> GetAsync(DateOnly weekStart, CancellationToken cancellationToken = default)
    {
        TimeZoneInfo zone = clock.LocalTimeZone;
        DateTimeOffset from = LocalCalendar.ToInstant(weekStart, TimeOnly.MinValue, zone);
        DateTimeOffset to = LocalCalendar.ToInstant(weekStart.AddDays(DaysPerWeek), TimeOnly.MinValue, zone);

        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        IQueryable<ReviewLog> week = db.ReviewLogs.Where(l => l.ReviewedAt >= from && l.ReviewedAt < to);

        // A lookup in a popup is recorded as a lapse (D11) but is not a review the learner did.
        IQueryable<ReviewLog> answers = week.Where(l => l.QuestionType != QuestionType.Lookup);

        int learned = await answers
            .Where(l => l.StateBefore == CardState.New)
            .Select(l => l.ItemId)
            .Distinct()
            .CountAsync(cancellationToken);

        int matureAnswers = await answers.CountAsync(l => l.StateBefore == CardState.Review, cancellationToken);
        int matureRemembered = await answers.CountAsync(l => l.StateBefore == CardState.Review && l.Rating != ReviewRating.Again, cancellationToken);

        // Local days cannot be computed in SQLite (no time zones), so only this week's timestamps are read.
        List<DateTimeOffset> times = await answers.Select(l => l.ReviewedAt).ToListAsync(cancellationToken);
        int days = times.Select(t => LocalCalendar.LocalDate(t, zone)).Distinct().Count();

        List<string> forgotten = await week
            .Where(l => l.Rating == ReviewRating.Again)
            .GroupBy(l => l.ItemId)
            .Select(g => new { ItemId = g.Key, Count = g.Count() })
            .Join(db.Items, g => g.ItemId, i => i.Id, (g, i) => new { i.Term, g.Count, i.Id })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Id)
            .Take(MostForgottenCount)
            .Select(x => x.Term)
            .ToListAsync(cancellationToken);

        double? retention = matureAnswers == 0 ? null : (double)matureRemembered / matureAnswers;
        return new WeeklyReport(weekStart, learned, times.Count, retention, days, forgotten);
    }
}