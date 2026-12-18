using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorTimelineView
{
    private readonly DispatcherTimer _scrubTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };

    private void ConfigureEdgeScroll()
    {
        _scrubTimer.Tick += (_, _) =>
        {
            if (_scrubbing && _window.AdvanceScrubEdge(Fraction(_lastX), .033)) Notify();
        };
        PointerCaptureLost += (_, _) => EndPointerGesture();
        DetachedFromVisualTree += (_, _) => EndPointerGesture();
    }

    private void EndPointerGesture()
    {
        _scrubTimer.Stop();
        _scrubbing = _panning = false;
    }
}