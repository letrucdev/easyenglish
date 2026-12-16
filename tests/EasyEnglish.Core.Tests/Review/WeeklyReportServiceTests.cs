using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Tests.Data;

using Microsoft.Extensions.Time.Testing;

using static EasyEnglish.Core.Tests.Reminders.ReminderScheduleTests;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class WeeklyReportServiceTests : IDisposable
{
    private static readonly DateOnly Week = new(2026, 12, 14);
    private static readonly string[] ForgottenMostFirst = ["beta", "gamma", "alpha"];

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private NotebookService notebook = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(Local(2026, 12, 20, 20, 0));
        clock.SetLocalTimeZone(Hanoi);
        notebook = new NotebookService(database, new FixedReviewOptions(ReviewOptions.Default), clock) { EnableFuzzing = false };
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task GetAsync_WeekOfReviews_CountsLearnedReviewsRetentionDaysAndMostForgotten()
    {
        long alpha = await SaveAsync("alpha");
        long beta = await SaveAsync("beta");
        long gamma = await SaveAsync("gamma");
        await AddLogsAsync(
            // Monday 00:30 local is 2026-12-13 17:30 UTC: inside the local week.
            Log(alpha, ReviewRating.Good, CardState.New, Local(2026, 12, 14, 0, 30)),
            Log(alpha, ReviewRating.Good, CardState.Review, Local(2026, 12, 16, 9, 0)),
            Log(beta, ReviewRating.Again, CardState.Review, Local(2026, 12, 16, 9, 5)),
            Log(beta, ReviewRating.Again, CardState.Relearning, Local(2026, 12, 17, 8, 0)),
            Log(alpha, ReviewRating.Again, CardState.Review, Local(2026, 12, 17, 8, 5)),
            // A lookup is a lapse, not a review: it counts only towards "most forgotten".
            Log(gamma, ReviewRating.Again, CardState.Review, Local(2026, 12, 18, 10, 0), QuestionType.Lookup),
            Log(gamma, ReviewRating.Again, CardState.Review, Local(2026, 12, 18, 11, 0), QuestionType.Lookup),
            // Outside the week, on each side.
            Log(alpha, ReviewRating.Again, CardState.Review, Local(2026, 12, 13, 23, 59)),
            Log(beta, ReviewRating.Again, CardState.Review, Local(2026, 12, 21, 0, 0)));

        WeeklyReport report = await Service().GetAsync(Week);

        Assert.AreEqual(1, report.ItemsLearned);
        Assert.AreEqual(5, report.Reviews);
        Assert.AreEqual(1.0 / 3, report.Retention!.Value, 1e-9);
        Assert.AreEqual(3, report.DaysStudied);
        CollectionAssert.AreEqual(ForgottenMostFirst, report.MostForgotten.ToArray());
        Assert.IsTrue(report.HasActivity);
    }

    [TestMethod]
    public async Task GetAsync_NoReviews_HasNoActivityAndNoRetention()
    {
        await SaveAsync("alpha");

        WeeklyReport report = await Service().GetAsync(Week);

        Assert.AreEqual(new WeeklyReport(Week, 0, 0, null, 0, report.MostForgotten), report);
        Assert.IsEmpty(report.MostForgotten);
        Assert.IsFalse(report.HasActivity);
    }

    [TestMethod]
    public void CurrentWeekStart_SundayEvening_IsThatWeeksMonday() =>
        Assert.AreEqual(Week, Service().CurrentWeekStart());

    private WeeklyReportService Service() => new(database, clock);

    private async Task<long> SaveAsync(string term) =>
        (await notebook.SaveAsync(new NotebookEntry(ItemKind.Word, term, "nghĩa", null, new EntryContext($"A {term} here.", null, null)))).ItemId;

    private async Task AddLogsAsync(params ReviewLog[] logs)
    {
        await using EasyEnglishDbContext db = database.CreateDbContext();
        db.ReviewLogs.AddRange(logs);
        await db.SaveChangesAsync();
    }

    private static ReviewLog Log(long itemId, ReviewRating rating, CardState before, DateTimeOffset at, QuestionType type = QuestionType.Meaning) =>
        new() { ItemId = itemId, Rating = rating, StateBefore = before, ReviewedAt = at, QuestionType = type };
}