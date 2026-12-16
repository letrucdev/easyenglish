using System.Text.Json;
using System.Text.Json.Serialization;

using EasyEnglish.Core.Data;
using EasyEnglish.Core.Review;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Notebook;

public sealed record ImportSummary(int Added, int Merged);

// Manual export and import of the whole notebook as one JSON file (decision D28, phase 2 Q6).
public sealed class NotebookTransfer(IDbContextFactory<EasyEnglishDbContext> contextFactory, TimeProvider clock)
{
    public const int FormatVersion = 1;
    public const string Format = "easyenglish-notebook";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<int> ExportAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        List<NotebookItem> items = await db.Items
            .AsNoTracking()
            .Include(i => i.Contexts)
            .Include(i => i.Card)
            .OrderBy(i => i.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        ILookup<long, ReviewLog> logs = (await db.ReviewLogs.AsNoTracking().OrderBy(l => l.Id).ToListAsync(cancellationToken)).ToLookup(l => l.ItemId);

        ExportFile file = new(Format, FormatVersion, clock.GetUtcNow(), items.Select(i => ToExport(i, logs[i.Id])).ToList());
        await JsonSerializer.SerializeAsync(destination, file, Json, cancellationToken);
        return items.Count;
    }

    // Items already in the notebook keep their card and history and gain the contexts they lack; others are added whole.
    public async Task<ImportSummary> ImportAsync(Stream source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ExportFile? file;
        try
        {
            file = await JsonSerializer.DeserializeAsync<ExportFile>(source, Json, cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The file is not an EasyEnglish notebook export.", exception);
        }

        if (file is null || file.Format != Format || file.Items is null)
        {
            throw new InvalidDataException("The file is not an EasyEnglish notebook export.");
        }

        if (file.Version > FormatVersion)
        {
            throw new InvalidDataException($"The file was written by a newer EasyEnglish (format {file.Version}).");
        }

        DateTimeOffset now = clock.GetUtcNow();
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        int added = 0;
        int merged = 0;
        foreach (ExportItem exported in file.Items)
        {
            if (string.IsNullOrWhiteSpace(exported.Term) || !Enum.IsDefined(exported.Kind))
            {
                continue;
            }

            string normalized = TermNormalizer.Normalize(exported.Term);
            NotebookItem? existing = await db.Items
                .Include(i => i.Contexts)
                .SingleOrDefaultAsync(i => i.Kind == exported.Kind && i.NormalizedTerm == normalized, cancellationToken);
            if (existing is not null)
            {
                HashSet<string> known = existing.Contexts.Select(c => c.Sentence).ToHashSet(StringComparer.Ordinal);
                foreach (ExportContext context in exported.Contexts ?? [])
                {
                    if (!string.IsNullOrWhiteSpace(context.Sentence) && known.Add(context.Sentence.Trim()))
                    {
                        existing.Contexts.Add(ToContext(context));
                    }
                }

                merged++;
                continue;
            }

            NotebookItem item = new()
            {
                Kind = exported.Kind,
                Term = Clip(exported.Term.Trim(), NotebookLimits.TermMaxLength),
                NormalizedTerm = Clip(normalized, NotebookLimits.TermMaxLength),
                Meaning = Clip(exported.Meaning ?? string.Empty, NotebookLimits.MeaningMaxLength),
                ExplanationJson = exported.ExplanationJson,
                MemoryHookJson = exported.MemoryHookJson,
                CreatedAt = exported.CreatedAt,
                Card = ToCard(exported.Card, now),
            };
            foreach (ExportContext context in exported.Contexts ?? [])
            {
                if (!string.IsNullOrWhiteSpace(context.Sentence))
                {
                    item.Contexts.Add(ToContext(context));
                }
            }

            db.Items.Add(item);
            await db.SaveChangesAsync(cancellationToken);
            foreach (ExportLog log in exported.Reviews ?? [])
            {
                db.ReviewLogs.Add(new ReviewLog
                {
                    ItemId = item.Id,
                    Rating = log.Rating,
                    QuestionType = log.QuestionType,
                    ReviewedAt = log.ReviewedAt,
                    ElapsedDays = log.ElapsedDays,
                    ScheduledDays = log.ScheduledDays,
                    StateBefore = log.StateBefore,
                });
            }

            added++;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ImportSummary(added, merged);
    }

    private static ExportItem ToExport(NotebookItem item, IEnumerable<ReviewLog> logs) => new(
        item.Kind,
        item.Term,
        item.Meaning,
        item.ExplanationJson,
        item.MemoryHookJson,
        item.CreatedAt,
        item.Contexts.OrderBy(c => c.Id).Select(c => new ExportContext(c.Sentence, c.SurfaceForm, c.SourceApp, c.CapturedAt)).ToList(),
        item.Card is { } card ? new ExportCard(card.State, card.Step, card.Stability, card.Difficulty, card.Due, card.LastReview, card.Reps, card.Lapses, card.IsLeech) : null,
        logs.Select(l => new ExportLog(l.Rating, l.QuestionType, l.ReviewedAt, l.ElapsedDays, l.ScheduledDays, l.StateBefore)).ToList());

    private static ItemContext ToContext(ExportContext context) => new()
    {
        Sentence = Clip(context.Sentence.Trim(), NotebookLimits.SentenceMaxLength),
        SurfaceForm = context.SurfaceForm is null ? null : Clip(context.SurfaceForm, NotebookLimits.SurfaceFormMaxLength),
        SourceApp = context.SourceApp is null ? null : Clip(context.SourceApp, NotebookLimits.SourceAppMaxLength),
        CapturedAt = context.CapturedAt,
    };

    private static ReviewCard ToCard(ExportCard? exported, DateTimeOffset now)
    {
        ReviewCard card = new();
        if (exported is null || !Enum.IsDefined(exported.State))
        {
            card.Apply(CardMemory.New(now));
            return card;
        }

        card.Apply(new CardMemory(exported.State, exported.Step, exported.Stability, exported.Difficulty, exported.Due, exported.LastReview));
        card.Reps = Math.Max(0, exported.Reps);
        card.Lapses = Math.Max(0, exported.Lapses);
        card.IsLeech = exported.IsLeech;
        return card;
    }

    private static string Clip(string text, int maxLength) => text.Length <= maxLength ? text : text[..maxLength];

    private sealed record ExportFile(string Format, int Version, DateTimeOffset ExportedAt, List<ExportItem>? Items);

    private sealed record ExportItem(
        ItemKind Kind,
        string Term,
        string? Meaning,
        string? ExplanationJson,
        string? MemoryHookJson,
        DateTimeOffset CreatedAt,
        List<ExportContext>? Contexts,
        ExportCard? Card,
        List<ExportLog>? Reviews);

    private sealed record ExportContext(string Sentence, string? SurfaceForm, string? SourceApp, DateTimeOffset CapturedAt);

    private sealed record ExportCard(
        CardState State,
        int? Step,
        double? Stability,
        double? Difficulty,
        DateTimeOffset Due,
        DateTimeOffset? LastReview,
        int Reps,
        int Lapses,
        bool IsLeech);

    private sealed record ExportLog(ReviewRating Rating, QuestionType QuestionType, DateTimeOffset ReviewedAt, int ElapsedDays, int ScheduledDays, CardState StateBefore);
}