using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Timeline;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorTimelineView : EditorTimelineSurface
{
    private const double Pad = 12;
    private const double Names = EditorTimelineChrome.TrackWidth;
    private EditorTimelineWindow _window = new(30);
    private bool _scrubbing, _panning;
    private bool _tracksExpanded = true;
    private double _lastX;
    public EditorTimelineWindow Window => _window;
    public event Action? ViewChanged;
    public event Action? SeekStarted;
    private double WidthForTime => Math.Max(1, Bounds.Width - Names - 2 * Pad);
    private double Fraction(double x) => (x - Names - Pad) / WidthForTime;
    private double X(long tick) => Names + Pad + _window.FractionAt(tick) * WidthForTime;

    public EditorTimelineView()
    {
        ClipToBounds = true;
        Focusable = true;
        MinHeight = 52;
        ConfigureEdgeScroll();
    }

    public void BindWindow(EditorTimelineWindow window) { _window = window; Notify(); }
    public void Reset(int tickRate) { _window = new(tickRate); Notify(); }
    public void SetLiveTick(long tick) { _window.SetLiveTick(tick); Notify(); }
    public void Follow() { _window.Follow(); Notify(); }
    public void Zoom(double factor) { _window.Zoom(factor, .5); Notify(); }
    public void Fit() { _window.Fit(); Notify(); }
    public void ScrollTo(double fraction) { _window.ScrollTo(fraction); Notify(); }
    public bool TryLocate(string? text)
    {
        if (!_window.TryLocate(text)) return false;
        long tick = _window.CursorTick;
        SeekStarted?.Invoke();
        _window.Locate(tick);
        Notify();
        return true;
    }
    public void LocateTick(long tick) { SeekStarted?.Invoke(); _window.Locate(tick); Notify(); }
    private void Notify() { InvalidateVisual(); ViewChanged?.Invoke(); }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);
        if (point.Position.X < Names && point.Properties.IsLeftButtonPressed &&
            point.Position.Y >= TimeHeaderHeight && RowAt(point.Position.Y) == 0)
        { _tracksExpanded = !_tracksExpanded; _trackOffset = 0; Notify(); e.Handled = true; return; }
        if (point.Position.X < Names && point.Properties.IsLeftButtonPressed &&
            point.Position.Y >= TimeHeaderHeight && _tracksExpanded && RowAt(point.Position.Y) == 4)
        { _mechanismsExpanded = !_mechanismsExpanded; _trackOffset = Math.Min(_trackOffset, MaxTrackOffset); Notify(); e.Handled = true; return; }
        if (point.Position.X < Names || (!point.Properties.IsLeftButtonPressed && !point.Properties.IsMiddleButtonPressed)) return;
        if (point.Properties.IsLeftButtonPressed && (TryPickMechanism(point.Position, e.ClickCount) || TryPickEvents(point.Position)))
        { e.Handled = true; return; }
        Focus(); _lastX = point.Position.X;
        _panning = point.Properties.IsMiddleButtonPressed; _scrubbing = !_panning;
        e.Pointer.Capture(this);
        if (_scrubbing) { SeekStarted?.Invoke(); SeekAt(_lastX); _scrubTimer.Start(); }
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_scrubbing && !_panning) return;
        double x = e.GetPosition(this).X;
        if (_scrubbing) SeekAt(x);
        else { _window.Pan((_lastX - x) / WidthForTime); Notify(); }
        _lastX = x; e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_scrubbing && !_panning) return;
        if (_scrubbing) SeekAt(e.GetPosition(this).X);
        EndPointerGesture();
        e.Pointer.Capture(null); e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (_scrubbing || _panning || e.Delta.Y == 0) return;
        if (e.GetPosition(this).X < Names) { ScrollTracks(e.Delta.Y); e.Handled = true; return; }
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) _window.Pan(-e.Delta.Y * .15);
        else _window.Zoom(Math.Pow(.8, e.Delta.Y), Fraction(e.GetPosition(this).X));
        Notify(); e.Handled = true;
    }

    private void SeekAt(double x) { _window.ScrubAt(Fraction(x)); Notify(); }
}