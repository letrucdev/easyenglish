using EasyEnglish.Core.Review;

namespace EasyEnglish.App.Infrastructure;

// How many items wait for review (D25): read once after anything that changes it, shown by the tray and the
// navigation badge, which listen to Changed.
public sealed class DueCount(ReviewService review)
{
    public event EventHandler<int>? Changed;

    public int Current { get; private set; }

    public async Task RefreshAsync()
    {
        Current = (await review.GetCountsAsync()).Total;
        Changed?.Invoke(this, Current);
    }
}