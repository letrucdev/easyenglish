using EasyEnglish.Core.Data;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Tests.Data;

// An in-memory SQLite database that lives as long as its open connection, migrated like the real one.
internal sealed class SqliteTestDatabase : IDbContextFactory<EasyEnglishDbContext>, IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly DbContextOptions<EasyEnglishDbContext> options;

    public SqliteTestDatabase()
    {
        connection.Open();
        options = new DbContextOptionsBuilder<EasyEnglishDbContext>().UseSqlite(connection).Options;
        using EasyEnglishDbContext db = CreateDbContext();
        db.Database.Migrate();
    }

    public EasyEnglishDbContext CreateDbContext() => new(options);

    public long QueryScalar(string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public void Dispose() => connection.Dispose();
}