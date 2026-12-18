using System.Collections.ObjectModel;

namespace EasyEnglish.App.Infrastructure;

public static class CollectionExtensions
{
    // Replaces the items of a bound list in place, so the list keeps its binding.
    public static void Fill<T>(this ObservableCollection<T> target, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(items);
        target.Clear();
        foreach (T item in items)
        {
            target.Add(item);
        }
    }
}