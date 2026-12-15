using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Notebook;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EasyEnglish.Core.Data;

public sealed class EasyEnglishDbContext(DbContextOptions<EasyEnglishDbContext> options) : DbContext(options)
{
    // SQLite has no native timestamp type; this stores the current UTC time as Unix milliseconds (decision D31).
    public const string UnixMillisecondsNowSql = "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))";

    public DbSet<NotebookItem> Items => Set<NotebookItem>();

    public DbSet<ItemContext> Contexts => Set<ItemContext>();

    public DbSet<AiResult> AiResults => Set<AiResult>();

    public DbSet<AiUsageRecord> AiUsage => Set<AiUsageRecord>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UnixMillisecondsConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureItems(modelBuilder.Entity<NotebookItem>());
        ConfigureContexts(modelBuilder.Entity<ItemContext>());
        ConfigureAiResults(modelBuilder.Entity<AiResult>());
        ConfigureAiUsage(modelBuilder.Entity<AiUsageRecord>());
    }

    public static string EnumCheckSql<TEnum>(string column)
        where TEnum : struct, Enum
    {
        IEnumerable<string> quoted = Enum.GetNames<TEnum>().Select(name => $"'{name}'");
        return $"\"{column}\" IN ({string.Join(", ", quoted)})";
    }

    private static void ConfigureItems(EntityTypeBuilder<NotebookItem> item)
    {
        item.ToTable("Items", table => table.HasCheckConstraint("CK_Items_Kind", EnumCheckSql<ItemKind>(nameof(NotebookItem.Kind))));
        item.Property(i => i.Kind).HasConversion<string>();
        item.Property(i => i.Term).HasMaxLength(NotebookLimits.TermMaxLength);
        item.Property(i => i.NormalizedTerm).HasMaxLength(NotebookLimits.TermMaxLength);
        item.Property(i => i.Meaning).HasMaxLength(NotebookLimits.MeaningMaxLength);
        item.Property(i => i.CreatedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
        item.HasIndex(i => new { i.Kind, i.NormalizedTerm }).IsUnique();
        item.HasMany(i => i.Contexts).WithOne().HasForeignKey(c => c.ItemId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureContexts(EntityTypeBuilder<ItemContext> context)
    {
        context.ToTable("Contexts");
        context.Property(c => c.Sentence).HasMaxLength(NotebookLimits.SentenceMaxLength);
        context.Property(c => c.SurfaceForm).HasMaxLength(NotebookLimits.SurfaceFormMaxLength);
        context.Property(c => c.SourceApp).HasMaxLength(NotebookLimits.SourceAppMaxLength);
        context.Property(c => c.CapturedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
    }

    private static void ConfigureAiResults(EntityTypeBuilder<AiResult> result)
    {
        result.ToTable("AiResults", table => table.HasCheckConstraint("CK_AiResults_Provider", EnumCheckSql<AiProvider>(nameof(AiResult.Provider))));
        result.HasKey(r => r.CacheKey);
        result.Property(r => r.CacheKey).HasMaxLength(AiResult.CacheKeyLength).IsFixedLength();
        result.Property(r => r.Provider).HasConversion<string>();
        result.Property(r => r.Model).HasMaxLength(AiResult.ModelMaxLength);
        result.Property(r => r.CreatedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
    }

    private static void ConfigureAiUsage(EntityTypeBuilder<AiUsageRecord> usage)
    {
        usage.ToTable("AiUsage", table => table.HasCheckConstraint("CK_AiUsage_Provider", EnumCheckSql<AiProvider>(nameof(AiUsageRecord.Provider))));
        usage.Property(u => u.Provider).HasConversion<string>();
        usage.Property(u => u.Model).HasMaxLength(AiResult.ModelMaxLength);
        usage.Property(u => u.CreatedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
        // Serves the monthly spending sum, which filters on CreatedAt.
        usage.HasIndex(u => u.CreatedAt);
    }
}