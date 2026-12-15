using EasyEnglish.Core.Data;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Notebook;

public sealed class NotebookService(IDbContextFactory<EasyEnglishDbContext> contextFactory, TimeProvider clock)
{
    public async Task<ExistingItem?> FindAsync(ItemKind kind, string term, CancellationToken cancellationToken = default)
    {
        string normalized = TermNormalizer.Normalize(term);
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
        string normalized = TermNormalizer.Normalize(entry.Term);
        DateTimeOffset now = clock.GetUtcNow();

        await using EasyEnglishDbContext db = await contextFactory.CreateDbContextAsync(cancellationToken);
        NotebookItem? existing = await db.Items
            .SingleOrDefaultAsync(i => i.Kind == entry.Kind && i.NormalizedTerm == normalized, cancellationToken);

        ItemContext? context = CreateContext(entry.Context, now);

        if (existing is not null)
        {
            if (context is not null)
            {
                context.ItemId = existing.Id;
                db.Contexts.Add(context);
                await db.SaveChangesAsync(cancellationToken);
            }

            return new SaveReceipt(SaveOutcome.MergedIntoExisting, existing.Id, context?.Id);
        }

        NotebookItem item = new()
        {
            Kind = entry.Kind,
            Term = entry.Term.Trim(),
            NormalizedTerm = normalized,
            Meaning = entry.Meaning,
            ExplanationJson = entry.ExplanationJson,
            CreatedAt = now,
        };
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

        if (receipt.ContextId is long contextId)
        {
            await db.Contexts.Where(c => c.Id == contextId).ExecuteDeleteAsync(cancellationToken);
        }
    }

    private static ItemContext? CreateContext(EntryContext? context, DateTimeOffset now)
    {
        if (context is null || string.IsNullOrWhiteSpace(context.Sentence))
        {
            return null;
        }

        return new ItemContext
        {
            Sentence = context.Sentence.Trim(),
            SurfaceForm = context.SurfaceForm,
            SourceApp = context.SourceApp,
            CapturedAt = now,
        };
    }
}