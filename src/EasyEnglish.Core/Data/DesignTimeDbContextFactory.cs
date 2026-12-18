using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EasyEnglish.Core.Data;

// Used only by `dotnet ef` to build migrations; the app passes its own connection string at runtime.
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EasyEnglishDbContext>
{
    public EasyEnglishDbContext CreateDbContext(string[] args)
    {
        DbContextOptions<EasyEnglishDbContext> options = new DbContextOptionsBuilder<EasyEnglishDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;
        return new EasyEnglishDbContext(options);
    }
}