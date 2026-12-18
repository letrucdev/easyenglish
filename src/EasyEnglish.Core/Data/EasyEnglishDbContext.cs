using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EasyEnglish.Core.Data;

public sealed class EasyEnglishDbContext(DbContextOptions<EasyEnglishDbContext> options) : DbContext(options)
{
    // SQLite has no native timestamp type; the current UTC time as Unix milliseconds (D31), with unixepoch('subsec')
    // from SQLite 3.42 (D75): https://sqlite.org/lang_datefunc.html
    public const string UnixMillisecondsNowSql = "(CAST(unixepoch('subsec') * 1000 AS INTEGER))";

    public DbSet<NotebookItem> Items => Set<NotebookItem>();

    public DbSet<ItemContext> Contexts => Set<ItemContext>();

    public DbSet<ReviewCard> Cards => Set<ReviewCard>();

    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();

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
        ConfigureCards(modelBuilder.Entity<ReviewCard>());
        ConfigureReviewLogs(modelBuilder.Entity<ReviewLog>());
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
        // A copy of Term made by TermNormalizer, for the unique index below (D76).
        item.Property(i => i.NormalizedTerm).HasMaxLength(NotebookLimits.TermMaxLength);
        item.Property(i => i.Meaning).HasMaxLength(NotebookLimits.MeaningMaxLength);
        item.Property(i => i.CreatedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
        item.HasIndex(i => new { i.Kind, i.NormalizedTerm }).IsUnique();
        item.HasMany(i => i.Contexts).WithOne().HasForeignKey(c => c.ItemId).OnDelete(DeleteBehavior.Cascade);
        item.HasOne(i => i.Card).WithOne().HasForeignKey<ReviewCard>(c => c.ItemId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureContexts(EntityTypeBuilder<ItemContext> context)
    {
        context.ToTable("Contexts");
        context.Property(c => c.Sentence).HasMaxLength(NotebookLimits.SentenceMaxLength);
        context.Property(c => c.SurfaceForm).HasMaxLength(NotebookLimits.SurfaceFormMaxLength);
        context.Property(c => c.SourceApp).HasMaxLength(NotebookLimits.SourceAppMaxLength);
        context.Property(c => c.CapturedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
    }

    private static void ConfigureCards(EntityTypeBuilder<ReviewCard> card)
    {
        card.ToTable("Cards", table => table.HasCheckConstraint("CK_Cards_State", EnumCheckSql<CardState>(nameof(ReviewCard.State))));
        card.HasKey(c => c.ItemId);
        card.Property(c => c.ItemId).ValueGeneratedNever();
        card.Property(c => c.State).HasConversion<string>();
        card.Ignore(c => c.Memory);

        // A new card (D75): the values of CardMemory.New, so every insert path, including migrations, gets them; Step
        // has no default because null (the Review state) is a valid value EF would otherwise leave out.
        card.Property(c => c.State).HasDefaultValue(CardState.New);
        card.Property(c => c.Due).HasDefaultValueSql(UnixMillisecondsNowSql);
        card.Property(c => c.Reps).HasDefaultValue(0);
        card.Property(c => c.Lapses).HasDefaultValue(0);
        card.Property(c => c.IsLeech).HasDefaultValue(false);
        // Every answer and lookup raises Reps, so it tells whether the card changed since it was read (D89).
        card.Property(c => c.Reps).IsConcurrencyToken();
        // Serves the due count and the review queue, which filter and sort on Due.
        card.HasIndex(c => c.Due);
    }

    private static void ConfigureReviewLogs(EntityTypeBuilder<ReviewLog> log)
    {
        log.ToTable("ReviewLogs", table =>
        {
            table.HasCheckConstraint("CK_ReviewLogs_Rating", EnumCheckSql<ReviewRating>(nameof(ReviewLog.Rating)));
            table.HasCheckConstraint("CK_ReviewLogs_QuestionType", EnumCheckSql<QuestionType>(nameof(ReviewLog.QuestionType)));
            table.HasCheckConstraint("CK_ReviewLogs_StateBefore", EnumCheckSql<CardState>(nameof(ReviewLog.StateBefore)));
        });
        log.Property(l => l.Rating).HasConversion<string>();
        log.Property(l => l.QuestionType).HasConversion<string>();
        log.Property(l => l.StateBefore).HasConversion<string>();
        log.Property(l => l.ReviewedAt).HasDefaultValueSql(UnixMillisecondsNowSql);
        log.HasOne<NotebookItem>().WithMany(i => i.ReviewLogs).HasForeignKey(l => l.ItemId).OnDelete(DeleteBehavior.Cascade);
        // SQLite does not index foreign keys: ItemId serves the cascade delete and the weekly report's join; ReviewedAt
        // serves the daily new-item count and the weekly report, which filter on it.
        log.HasIndex(l => l.ItemId);
        log.HasIndex(l => l.ReviewedAt);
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