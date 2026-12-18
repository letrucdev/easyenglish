using EasyEnglish.Core.Capture;

namespace EasyEnglish.Core.Tests.Capture;

[TestClass]
public sealed class SelectionGestureDetectorTests
{
    private static readonly GestureMetrics Metrics = new(DragWidth: 4, DragHeight: 4, DoubleClickWidth: 4, DoubleClickHeight: 4, DoubleClickMilliseconds: 500);
    private static readonly ScreenPoint Origin = new(100, 100);

    [TestMethod]
    public void OnLeftButtonUp_DragOverText_ReturnsDrag()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(new ScreenPoint(160, 100), shiftIsDown: false);

        Assert.AreEqual(SelectionGesture.Drag, gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_DragStartedOutsideText_ReturnsNull()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: false);

        SelectionGesture? gesture = detector.OnLeftButtonUp(new ScreenPoint(160, 100), shiftIsDown: false);

        Assert.IsNull(gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_MovementWithinDragThreshold_IsPlainClick()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(new ScreenPoint(104, 104), shiftIsDown: false);

        Assert.IsNull(gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_SecondClickInTimeAndPlace_ReturnsMultiClick()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);
        detector.OnLeftButtonUp(Origin, shiftIsDown: false);
        detector.OnLeftButtonDown(new ScreenPoint(101, 101), 300, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(new ScreenPoint(101, 101), shiftIsDown: false);

        Assert.AreEqual(SelectionGesture.MultiClick, gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_SecondClickTooLate_IsPlainClick()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);
        detector.OnLeftButtonUp(Origin, shiftIsDown: false);
        detector.OnLeftButtonDown(Origin, 501, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(Origin, shiftIsDown: false);

        Assert.IsNull(gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_SecondClickTooFarAway_IsPlainClick()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);
        detector.OnLeftButtonUp(Origin, shiftIsDown: false);
        detector.OnLeftButtonDown(new ScreenPoint(110, 100), 100, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(new ScreenPoint(110, 100), shiftIsDown: false);

        Assert.IsNull(gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_ShiftClickOverText_ReturnsShiftClick()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(Origin, shiftIsDown: true);

        Assert.AreEqual(SelectionGesture.ShiftClick, gesture);
    }

    [TestMethod]
    public void OnLeftButtonUp_ClickAfterDrag_StartsNewClickCount()
    {
        SelectionGestureDetector detector = new(Metrics);
        detector.OnLeftButtonDown(Origin, 0, cursorIsTextBeam: true);
        detector.OnLeftButtonUp(new ScreenPoint(160, 100), shiftIsDown: false);
        detector.OnLeftButtonDown(Origin, 100, cursorIsTextBeam: true);

        SelectionGesture? gesture = detector.OnLeftButtonUp(Origin, shiftIsDown: false);

        Assert.IsNull(gesture);
    }
}