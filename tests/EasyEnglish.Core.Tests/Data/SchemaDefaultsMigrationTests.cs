using EasyEnglish.Core.Data;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EasyEnglish.Core.Tests.Data;

// D75: the SchemaDefaults migration rebuilds every table in SQLite; the rows written before it must survive unchanged.
[TestClass]
public sealed class SchemaDefaultsMigrationTests
{
    private const string PreviousMigration = "20261216113107_ReviewScheduling";

    [TestMethod]
    public void Migrate_FromReviewScheduling_KeepsEveryRowAndAddsCardDefaults()
    {
        using SqliteConnection connection = new("Data Source=:memory:");
        connection.Open();
        DbContextOptions<EasyEnglishDbContext> options = new DbContextOptionsBuilder<EasyEnglishDbContext>().UseSqlite(connection).Options;
        using EasyEnglishDbContext db = new(options);
        db.GetService<IMigrator>().Migrate(PreviousMigration);
        Execute(connection, """
            INSERT INTO Items (Id, Kind, Term, NormalizedTerm, Meaning, CreatedAt) VALUES (7, 'Word', 'Take', 'take', 'lấy', 1700000000000);
            INSERT INTO Contexts (ItemId, Sentence, CapturedAt) VALUES (7, 'Take it.', 1700000000001);
            INSERT INTO Cards (ItemId, State, Step, Due, Reps, Lapses, IsLeech) VALUES (7, 'Review', NULL, 1700000500000, 4, 1, 0);
            INSERT INTO ReviewLogs (ItemId, Rating, QuestionType, ReviewedAt, ElapsedDays, ScheduledDays, StateBefore)
                VALUES (7, 'Good', 'Meaning', 1700000400000, 3, 9, 'Review');
            INSERT INTO AiUsage (Provider, Model, InputTokens, CachedInputTokens, OutputTokens, CostMicroUsd, PriceKnown, CreatedAt)
                VALUES ('Anthropic', 'm', 1, 0, 1, 25, 1, 1700000000002);
            """);

        db.Database.Migrate();

        Assert.AreEqual(1700000500000, Scalar(connection, "SELECT Due FROM Cards WHERE ItemId = 7"));
        Assert.AreEqual(4, Scalar(connection, "SELECT Reps FROM Cards WHERE ItemId = 7"));
        Assert.AreEqual(1, Scalar(connection, "SELECT COUNT(*) FROM Cards WHERE ItemId = 7 AND Step IS NULL AND State = 'Review'"));
        Assert.AreEqual(1700000400000, Scalar(connection, "SELECT ReviewedAt FROM ReviewLogs WHERE ItemId = 7"));
        Assert.AreEqual(1, Scalar(connection, "SELECT COUNT(*) FROM Contexts WHERE ItemId = 7"));
        Assert.AreEqual(25, Scalar(connection, "SELECT CostMicroUsd FROM AiUsage"));

        Execute(connection, "INSERT INTO Items (Id, Kind, Term, NormalizedTerm, Meaning) VALUES (8, 'Word', 'Run', 'run', 'chạy'); INSERT INTO Cards (ItemId) VALUES (8);");
        Assert.AreEqual(1, Scalar(connection, "SELECT COUNT(*) FROM Cards WHERE ItemId = 8 AND State = 'New' AND Reps = 0 AND Lapses = 0 AND IsLeech = 0 AND Due > 1700000000000"));
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static long Scalar(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }
}