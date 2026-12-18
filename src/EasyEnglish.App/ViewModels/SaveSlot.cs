using System.Data.Common;

using EasyEnglish.Core.Notebook;

using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.App.ViewModels;

// Remembers what one tick box saved so that unticking undoes exactly that (decision D10). Saves and undos run one
// after another, so a quick untick waits for the save it undoes instead of finding nothing to undo.
public sealed class SaveSlot(NotebookService notebook)
{
    private readonly List<SaveReceipt> receipts = [];
    private Task tail = Task.CompletedTask;

    public int Count => receipts.Count;

    public SaveOutcome? LastOutcome => receipts.Count == 0 ? null : receipts[^1].Outcome;

    // False when the notebook could not be written; the caller shows an error and unticks.
    public Task<bool> SaveAsync(IEnumerable<NotebookEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return RunAsync(async () =>
        {
            foreach (NotebookEntry entry in entries)
            {
                receipts.Add(await notebook.SaveAsync(entry));
            }
        });
    }

    public Task<bool> UndoAsync() => RunAsync(UndoAllAsync);

    // Saving again with a new meaning or context: the old save is undone first, in the same turn.
    public Task<bool> ReplaceAsync(IEnumerable<NotebookEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return RunAsync(async () =>
        {
            await UndoAllAsync();
            foreach (NotebookEntry entry in entries)
            {
                receipts.Add(await notebook.SaveAsync(entry));
            }
        });
    }

    private async Task UndoAllAsync()
    {
        for (int i = receipts.Count - 1; i >= 0; i--)
        {
            await notebook.UndoAsync(receipts[i]);
            receipts.RemoveAt(i);
        }
    }

    // Each call starts after the previous one ends; calls come from the UI thread, so the chain needs no lock.
    private Task<bool> RunAsync(Func<Task> work)
    {
        Task<bool> next = RunAfterAsync(tail, work);
        tail = next;
        return next;
    }

    private static async Task<bool> RunAfterAsync(Task previous, Func<Task> work)
    {
        // Each turn stands alone: a failed save before it must not fail every later tick and untick.
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
        try
        {
            await work();
            return true;
        }
        catch (Exception exception) when (exception is DbException or DbUpdateException or IOException)
        {
            return false;
        }
    }
}