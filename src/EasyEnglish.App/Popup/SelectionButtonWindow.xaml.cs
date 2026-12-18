using EasyEnglish.App.Infrastructure;
using EasyEnglish.Core.Capture;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

using Windows.Graphics;

namespace EasyEnglish.App.Popup;

public enum SelectionAction
{
    Translate,
    QuickSave,
    Speak,
}

// The small toolbar next to the cursor after a selection. It never takes focus, so the selection stays intact.
public sealed partial class SelectionButtonWindow : Window
{
    public const double ToolbarWidth = 112;
    public const double ToolbarHeight = 40;
    private const double CursorOffset = 10;
    private static readonly TimeSpan AutoHideAfter = TimeSpan.FromSeconds(6);

    private readonly DispatcherQueueTimer hideTimer;
    private readonly WindowFade fade;
    private RectInt32 bounds;

    public SelectionButtonWindow()
    {
        InitializeComponent();
        Title = Texts.AppDisplayName;
        WindowStyling.MakeFloating(this, takesFocus: false);
        App.Services.GetRequiredService<ThemeService>().Track(this);
        fade = new WindowFade(this);
        hideTimer = DispatcherQueue.CreateTimer();
        hideTimer.Interval = AutoHideAfter;
        hideTimer.IsRepeating = false;
        hideTimer.Tick += (_, _) => HideToolbar();
    }

    public event EventHandler<SelectionAction>? ActionInvoked;

    public bool IsShown { get; private set; }

    public void ShowAt(ScreenPoint cursor)
    {
        fade.Show(() =>
        {
            SetBusy(false);
            Place(cursor);
            AppWindow.Show(activateWindow: false);
        });
        IsShown = true;
        hideTimer.Stop();
        hideTimer.Start();
    }

    // Shown while the selection is read through the clipboard; the window never takes focus, so Ctrl+C still reaches the other app.
    public void ShowBusy(ScreenPoint cursor)
    {
        bool wasShown = IsShown;
        fade.Show(() =>
        {
            SetBusy(true);
            if (!wasShown)
            {
                Place(cursor);
            }

            AppWindow.Show(activateWindow: false);
        });
        IsShown = true;
        hideTimer.Stop();
    }

    public void HideToolbar()
    {
        hideTimer.Stop();
        IsShown = false;
        fade.Hide(() =>
        {
            AppWindow.Hide();
            SetBusy(false);
        });
    }

    public bool Contains(ScreenPoint point) =>
        IsShown
        && point.X >= bounds.X && point.X < bounds.X + bounds.Width
        && point.Y >= bounds.Y && point.Y < bounds.Y + bounds.Height;

    private void OnTranslateClick(object sender, RoutedEventArgs e) => Invoke(SelectionAction.Translate);

    private void OnQuickSaveClick(object sender, RoutedEventArgs e) => Invoke(SelectionAction.QuickSave);

    private void OnSpeakClick(object sender, RoutedEventArgs e) => Invoke(SelectionAction.Speak);

    private void Invoke(SelectionAction action) => ActionInvoked?.Invoke(this, action);

    private void Place(ScreenPoint cursor)
    {
        WindowStyling.PlaceNear(this, cursor, ToolbarWidth, ToolbarHeight, CursorOffset);
        bounds = new RectInt32(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
    }

    private void SetBusy(bool busy)
    {
        Buttons.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        BusyRing.IsActive = busy;
    }
}