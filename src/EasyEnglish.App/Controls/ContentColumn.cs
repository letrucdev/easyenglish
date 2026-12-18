using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.Foundation;

namespace EasyEnglish.App.Controls;

// The page content column: as wide as the page up to MaxContentWidth, always starting at the left edge.
// Use it instead of MaxWidth on a stretched element: WinUI centres such an element once its slot is wider than its
// MaxWidth, and inside a ScrollViewer it may even place it from its desired width and cut it off (docs/ui-layout.md).
public sealed partial class ContentColumn : Panel
{
    public const double DefaultMaxContentWidth = 1000;

    public static readonly DependencyProperty MaxContentWidthProperty = DependencyProperty.Register(
        nameof(MaxContentWidth),
        typeof(double),
        typeof(ContentColumn),
        new PropertyMetadata(DefaultMaxContentWidth, (d, _) => ((ContentColumn)d).InvalidateMeasure()));

    public double MaxContentWidth
    {
        get => (double)GetValue(MaxContentWidthProperty);
        set => SetValue(MaxContentWidthProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = Math.Min(availableSize.Width, MaxContentWidth);
        double desiredWidth = 0;
        double desiredHeight = 0;
        foreach (UIElement child in Children)
        {
            child.Measure(new Size(width, availableSize.Height));
            desiredWidth = Math.Max(desiredWidth, child.DesiredSize.Width);
            desiredHeight = Math.Max(desiredHeight, child.DesiredSize.Height);
        }

        return new Size(desiredWidth, desiredHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double width = Math.Min(finalSize.Width, MaxContentWidth);
        foreach (UIElement child in Children)
        {
            child.Arrange(new Rect(0, 0, width, finalSize.Height));
        }

        return finalSize;
    }
}