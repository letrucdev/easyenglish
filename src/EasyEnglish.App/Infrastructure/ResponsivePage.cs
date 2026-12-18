using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.Foundation;

namespace EasyEnglish.App.Infrastructure;

// Base class of every page (docs/ui-layout.md, rule 2). It picks the "Wide" or "Narrow" visual state from the width the
// page is measured with, before any child is measured. Switching later (in SizeChanged) lays the page out once with the
// old state at the new size, which squeezes controls to nearly zero width; a wrapping TextBox then keeps the height it
// had at that width.
public partial class ResponsivePage : Page
{
    private bool? isNarrow;

    // The page width below which the narrow layout is used; set it in the constructor.
    public double NarrowBelow { get; set; } = Responsive.NarrowBelow;

    public bool IsNarrow => isNarrow == true;

    protected virtual void OnLayoutModeChanged(bool narrow)
    {
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (!double.IsInfinity(availableSize.Width))
        {
            bool narrow = availableSize.Width < NarrowBelow;
            if (narrow != isNarrow)
            {
                isNarrow = narrow;
                VisualStateManager.GoToState(this, narrow ? Responsive.Narrow : Responsive.Wide, false);
                OnLayoutModeChanged(narrow);
            }
        }

        return base.MeasureOverride(availableSize);
    }
}