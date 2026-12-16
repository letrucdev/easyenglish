using EasyEnglish.Core.Review;

namespace EasyEnglish.App.Settings;

public sealed class ReviewOptionsSource(SettingsStore settings) : IReviewOptionsSource
{
    public ReviewOptions Current => new ReviewOptions(settings.Current.DesiredRetention, settings.Current.NewItemsPerDay).Clamp();
}