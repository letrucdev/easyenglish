using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

// Fixed options without fuzz (D51), so intervals in the tests are exact.
internal sealed class FixedReviewOptions(ReviewOptions? options = null) : IReviewOptionsSource
{
    public ReviewOptions Current { get; } = options ?? new ReviewOptions(ReviewOptions.Default.DesiredRetention, ReviewOptions.Default.NewItemsPerDay, enableFuzzing: false);
}