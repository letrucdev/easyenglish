using EasyEnglish.Core.Notebook;

namespace EasyEnglish.App.ViewModels;

// Remembers what one tick box saved so that unticking undoes exactly that (decision D10).
public sealed class SaveSlot(NotebookService notebook)
{
    private readonly List<SaveReceipt> receipts = [];

    public int Count => receipts.Count;

    public SaveOutcome? LastOutcome => receipts.Count == 0 ? null : receipts[^1].Outcome;

    public async Task SaveAsync(IEnumerable<NotebookEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        foreach (NotebookEntry entry in entries)
        {
            receipts.Add(await notebook.SaveAsync(entry));
        }
    }

    public async Task UndoAsync()
    {
        for (int i = receipts.Count - 1; i >= 0; i--)
        {
            await notebook.UndoAsync(receipts[i]);
        }

        receipts.Clear();
    }
}