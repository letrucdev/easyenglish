using System.Data.Common;

using EasyEnglish.Core.Data;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EasyEnglish.Core.Tests.Data;

// An in-memory SQLite database that lives as long as its open connection, migrated like the real one. It counts the
// SELECT queries EF Core runs, so a test can check that a loop does not query once per row (N+1).
internal sealed class SqliteTestDatabase : IDbContextFactory<EasyEnglishDbContext>, IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly QueryCounter counter = new();
    private readonly DbContextOptions<EasyEnglishDbContext> options;

    public SqliteTestDatabase()
    {
        connection.Open();
        options = new DbContextOptionsBuilder<EasyEnglishDbContext>().UseSqlite(connection).AddInterceptors(counter).Options;
        using EasyEnglishDbContext db = CreateDbContext();
        db.Database.Migrate();
        counter.Count = 0;
    }

    public int QueryCount
    {
        get => counter.Count;
        set => counter.Count = value;
    }

    public EasyEnglishDbContext CreateDbContext() => new(options);

    public long QueryScalar(string sql, params (string Name, object Value)[] parameters)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach ((string name, object value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    // The card's current answer count, which every answer must name (D89); 0 for a deleted item.
    public int Reps(long itemId) => (int)QueryScalar("SELECT Reps FROM Cards WHERE ItemId = $id", ("$id", itemId));

    public void Dispose() => connection.Dispose();

    private sealed class QueryCounter : DbCommandInterceptor
    {
        public int Count { get; set; }

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            CountIfQuery(command);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            CountIfQuery(command);
            return ValueTask.FromResult(result);
        }

        private void CountIfQuery(DbCommand command)
        {
            if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                Count++;
            }
        }
    }
}