using EasyEnglish.App.Settings;

using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

using Windows.UI;

namespace EasyEnglish.App.Infrastructure;

// Applies the theme chosen in Settings to every open window at once (D99). Application.RequestedTheme cannot change
// after start and would pin "Use system setting" to the theme of that moment, so each window's root carries it instead:
// https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.frameworkelement.requestedtheme
public sealed class ThemeService
{
    private readonly SettingsStore settings;
    private readonly List<Window> windows = [];
    private AppTheme applied;

    public ThemeService(SettingsStore settings)
    {
        this.settings = settings;
        applied = settings.Current.Theme;
        settings.Changed += OnSettingsChanged;
    }

    public ElementTheme Current => ToElementTheme(settings.Current.Theme);

    // Called once per window, after its content exists.
    public void Track(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        windows.Add(window);
        if (window.Content is FrameworkElement root)
        {
            // With "Use system setting" Windows can switch the theme underneath; the caption buttons follow it too.
            root.ActualThemeChanged += (_, _) => ColorCaptionButtons(window, root);
        }

        Apply(window, Current);
    }

    private static ElementTheme ToElementTheme(AppTheme theme) => theme switch
    {
        AppTheme.Light => ElementTheme.Light,
        AppTheme.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default,
    };

    private static void Apply(Window window, ElementTheme theme)
    {
        if (window.Content is not FrameworkElement root)
        {
            return;
        }

        root.RequestedTheme = theme;
        window.AppWindow.TitleBar.PreferredTheme = theme switch
        {
            ElementTheme.Light => TitleBarTheme.Light,
            ElementTheme.Dark => TitleBarTheme.Dark,
            _ => TitleBarTheme.UseDefaultAppMode,
        };
        ColorCaptionButtons(window, root);
    }

    // Caption buttons drawn over extended content keep their old colours after a change at run time, so they are set
    // again (the WinUI Gallery's TitleBarHelper does the same).
    private static void ColorCaptionButtons(Window window, FrameworkElement root)
    {
        Color foreground = root.ActualTheme == ElementTheme.Dark ? Colors.White : Colors.Black;
        AppWindowTitleBar bar = window.AppWindow.TitleBar;
        bar.ButtonForegroundColor = foreground;
        bar.ButtonHoverForegroundColor = foreground;
        bar.ButtonPressedForegroundColor = foreground;
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        AppTheme theme = settings.Current.Theme;
        if (theme == applied)
        {
            return;
        }

        applied = theme;
        foreach (Window window in windows)
        {
            window.DispatcherQueue.TryEnqueue(() => Apply(window, ToElementTheme(theme)));
        }
    }
}