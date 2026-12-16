using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Infrastructure;

// Pages switch between "Wide" and "Narrow" visual states from the width they actually get, which changes when the
// navigation pane opens or closes, not only when the window is resized (AdaptiveTrigger only sees the window).
public static class Responsive
{
    public const double NarrowBelow = 640;

    public const string Wide = nameof(Wide);
    public const string Narrow = nameof(Narrow);

    public static void Track(Control page, FrameworkElement root, double narrowBelow = NarrowBelow, Action<bool>? changed = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(root);
        bool? current = null;
        root.SizeChanged += (_, e) =>
        {
            bool narrow = e.NewSize.Width < narrowBelow;
            if (narrow == current)
            {
                return;
            }

            current = narrow;
            VisualStateManager.GoToState(page, narrow ? Narrow : Wide, false);
            changed?.Invoke(narrow);
        };
    }
}