namespace EasyEnglish.Core.Capture;

public readonly record struct ScreenPoint(int X, int Y);

public enum SelectionGesture
{
    Drag,
    MultiClick,
    ShiftClick,
}

public sealed record GestureMetrics(int DragWidth, int DragHeight, int DoubleClickWidth, int DoubleClickHeight, long DoubleClickMilliseconds);

// Turns low-level mouse button events into "the user probably just selected text" gestures.
public sealed class SelectionGestureDetector(GestureMetrics metrics)
{
    private ScreenPoint lastDownPoint;
    private long lastDownTime = long.MinValue;
    private bool lastDownOverText;
    private int clickCount;

    public void OnLeftButtonDown(ScreenPoint point, long timestampMilliseconds, bool cursorIsTextBeam)
    {
        bool continuesClicks =
            clickCount > 0
            && timestampMilliseconds - lastDownTime <= metrics.DoubleClickMilliseconds
            && Math.Abs(point.X - lastDownPoint.X) <= metrics.DoubleClickWidth / 2
            && Math.Abs(point.Y - lastDownPoint.Y) <= metrics.DoubleClickHeight / 2;

        clickCount = continuesClicks ? clickCount + 1 : 1;
        lastDownPoint = point;
        lastDownTime = timestampMilliseconds;
        lastDownOverText = cursorIsTextBeam;
    }

    public SelectionGesture? OnLeftButtonUp(ScreenPoint point, bool shiftIsDown)
    {
        if (!lastDownOverText)
        {
            return null;
        }

        bool dragged =
            Math.Abs(point.X - lastDownPoint.X) > metrics.DragWidth
            || Math.Abs(point.Y - lastDownPoint.Y) > metrics.DragHeight;

        if (dragged)
        {
            clickCount = 0;
            return SelectionGesture.Drag;
        }

        if (clickCount >= 2)
        {
            return SelectionGesture.MultiClick;
        }

        return shiftIsDown ? SelectionGesture.ShiftClick : null;
    }
}