using System.Text.Json;

using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Data;
using EasyEnglish.Core.Review;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EasyEnglish.Core.Notebook;

public sealed class NotebookService(
    IDbContextFactory<EasyEnglishDbContext> contextFactory,
    IReviewOptionsSource reviewOptions,
    TimeProvider clock)
{
    private const char LikeEscape = '\\';

    public async Task<ExistingItem?> FindAsync(ItemKind kind, string term, CancellationToken cancellationToken = default)
    {
        string normalized = NotebookLimits.TermKey(term);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Items
            .Where(i => i.Kind == kind && i.NormalizedTerm == normalized)
            .Select(i => new ExistingItem(i.Id, i.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Items.CountAsync(cancellationToken);
    }

    public async Task<SaveReceipt> SaveAsync(NotebookEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        try
        {
            return await SaveOnceAsync(entry, cancellationToken);
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || SqliteErrors.IsUniqueViolation(exception))
        {
            // Saved meanwhile by another popup (the unique term key), or its card answered meanwhile: once more, this
            // time as a merge into what is there now (D11).
            return await SaveOnceAsync(entry, cancellationToken);
        }
    }

    private async Task<SaveReceipt> SaveOnceAsync(NotebookEntry entry, CancellationToken cancellationToken)
    {
        string normalized = NotebookLimits.TermKey(entry.Term);
        DateTimeOffset now = clock.GetUtcNow();

        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? existing = await db.Items
            .Include(i => i.Card)
            .SingleOrDefaultAsync(i => i.Kind == entry.Kind && i.NormalizedTerm == normalized, cancellationToken);

        ItemContext? context = CreateContext(entry.Context, now);

        if (existing is not null)
        {
            if (context is not null)
            {
                context.ItemId = existing.Id;
                db.Contexts.Add(context);
            }

            // D11: needing to look an item up again means it was forgotten, so it counts as a lapse.
            CardSnapshot? before = null;
            ReviewLog? lookup = null;
            int? repsAfter = null;
            if (existing.Card is { State: not CardState.New } card)
            {
                before = card.Snapshot();
                lookup = CardUpdater.Apply(card, ReviewRating.Again, QuestionType.Lookup, now, reviewOptions.Current.CreateScheduler()).Log;
                db.ReviewLogs.Add(lookup);
                repsAfter = card.Reps;
            }

            await db.SaveChangesAsync(cancellationToken);
            return new SaveReceipt(SaveOutcome.MergedIntoExisting, existing.Id, context?.Id, before, lookup?.Id, repsAfter);
        }

        NotebookItem item = new()
        {
            Kind = entry.Kind,
            Term = NotebookLimits.Clip(entry.Term.Trim(), NotebookLimits.TermMaxLength),
            NormalizedTerm = normalized,
            Meaning = NotebookLimits.Clip(entry.Meaning, NotebookLimits.MeaningMaxLength),
            ExplanationJson = entry.ExplanationJson,
            CreatedAt = now,
            Card = new ReviewCard(),
        };
        item.Card.Apply(CardMemory.New(now));
        if (context is not null)
        {
            item.Contexts.Add(context);
        }

        db.Items.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return new SaveReceipt(SaveOutcome.Created, item.Id, context?.Id);
    }

    public async Task UndoAsync(SaveReceipt receipt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (receipt.Outcome == SaveOutcome.Created)
        {
            await db.Items.Where(i => i.Id == receipt.ItemId).ExecuteDeleteAsync(cancellationToken);
            return;
        }

        // ExecuteDelete commits on its own, so the steps share one transaction: an undo is whole or not at all.
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (receipt.ContextId is long contextId)
        {
            await db.Contexts.Where(c => c.Id == contextId).ExecuteDeleteAsync(cancellationToken);
        }

        // A card answered since the lookup keeps that answer and the lookup that led to it.
        ReviewCard? card = receipt.CardBefore is null ? null : await db.Cards.SingleOrDefaultAsync(c => c.ItemId == receipt.ItemId, cancellationToken);
        if (card is not null && card.Reps == receipt.RepsAfter)
        {
            card.Restore(receipt.CardBefore!);
            if (receipt.LookupLogId is long logId)
            {
                await db.ReviewLogs.Where(l => l.Id == logId).ExecuteDeleteAsync(cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> CountLeechesAsync(CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Cards.CountAsync(c => c.IsLeech, cancellationToken);
    }

    // Newest first; the search matches the English term or the Vietnamese meaning.
    public async Task<IReadOnlyList<NotebookRow>> ListAsync(NotebookQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        IQueryable<NotebookItem> items = db.Items.AsNoTracking();
        if (query.Kind is ItemKind kind)
        {
            items = items.Where(i => i.Kind == kind);
        }

        if (query.OnlyLeeches)
        {
            items = items.Where(i => i.Card!.IsLeech);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string term = TermNormalizer.Normalize(query.Search);
            string pattern = $"%{EscapeLike(query.Search.Trim())}%";
            items = items.Where(i => i.NormalizedTerm.Contains(term) || EF.Functions.Like(i.Meaning, pattern, LikeEscape.ToString()));
        }

        return await items
            .OrderByDescending(i => i.CreatedAt)
            .ThenByDescending(i => i.Id)
            .Select(i => new NotebookRow(i.Id, i.Kind, i.Term, i.Meaning, i.CreatedAt, i.Card!.State, i.Card.Due, i.Card.Lapses, i.Card.IsLeech))
            .ToListAsync(cancellationToken);
    }

    public async Task<NotebookDetail?> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? item = await db.Items
            .AsNoTracking()
            .Include(i => i.Card)
            .Include(i => i.Contexts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (item is null)
        {
            return null;
        }

        MemoryHook? hook = MemoryHooks.Read(item.MemoryHookJson);
        List<ItemContext> contexts = item.Contexts.NewestFirst().ToList();
        CardSnapshot card = item.Card?.Snapshot() ?? new CardSnapshot(CardMemory.New(item.CreatedAt), 0, 0, false);
        return new NotebookDetail(item.Id, item.Kind, item.Term, item.Meaning, item.CreatedAt, contexts, card, MemoryHooks.Latest(item), hook?.Examples ?? []);
    }

    public async Task<bool> UpdateMeaningAsync(long id, string meaning, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(meaning);
        string value = meaning.Trim();
        if (value.Length == 0 || value.Length > NotebookLimits.MeaningMaxLength)
        {
            throw new ArgumentException($"A meaning has 1 to {NotebookLimits.MeaningMaxLength} characters.", nameof(meaning));
        }

        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Items.Where(i => i.Id == id).ExecuteUpdateAsync(s => s.SetProperty(i => i.Meaning, value), cancellationToken) > 0;
    }

    public async Task SaveMemoryHookAsync(long id, MemoryHook hook, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hook);
        string json = JsonSerializer.Serialize(hook, AnalysisService.SerializerOptions);
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.Items.Where(i => i.Id == id).ExecuteUpdateAsync(s => s.SetProperty(i => i.MemoryHookJson, json), cancellationToken);
    }

    // Contexts, the card and the review history go with the item (ON DELETE CASCADE).
    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Items.Where(i => i.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }


    private static string EscapeLike(string text) => text
        .Replace(LikeEscape.ToString(), $"{LikeEscape}{LikeEscape}", StringComparison.Ordinal)
        .Replace("%", $"{LikeEscape}%", StringComparison.Ordinal)
        .Replace("_", $"{LikeEscape}_", StringComparison.Ordinal);

    private static ItemContext? CreateContext(EntryContext? context, DateTimeOffset now)
    {
        if (context is null || string.IsNullOrWhiteSpace(context.Sentence))
        {
            return null;
        }

        return new ItemContext
        {
            Sentence = NotebookLimits.Clip(context.Sentence.Trim(), NotebookLimits.SentenceMaxLength),
            SurfaceForm = NotebookLimits.ClipOrNull(context.SurfaceForm, NotebookLimits.SurfaceFormMaxLength),
            SourceApp = NotebookLimits.ClipOrNull(context.SourceApp, NotebookLimits.SourceAppMaxLength),
            CapturedAt = now,
        };
    }
}