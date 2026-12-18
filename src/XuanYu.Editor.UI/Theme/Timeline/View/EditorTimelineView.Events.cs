using Avalonia;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorTimelineView
{
    private IReadOnlyList<XyrScheduledEvent> _events = [];
    private int _totalEvents;
    private long? _selectedEvent;
    public event Action<IReadOnlyList<XyrScheduledEvent>>? EventsPicked;

    public void SetEvents(IReadOnlyList<XyrScheduledEvent> events, int total, bool resetSelection)
    {
        _events = events; _totalEvents = total;
        if (resetSelection || !_events.Any(item => item.Id == _selectedEvent)) _selectedEvent = null;
        InvalidateVisual();
    }

    public void LocateEvent(XyrScheduledEvent item)
    {
        SeekStarted?.Invoke();
        _selectedEvent = item.Id;
        _window.Locate(item.DueTick); Notify();
    }

    private double EventY => RowTop(2) + Track / 2;
    private IEnumerable<XyrScheduledEvent> InView() => _events.Where(item =>
        item.DueTick >= _window.Start && item.DueTick <= _window.Start + _window.Span);

    private bool TryPickEvents(Point point)
    {
        if (point.Y < TimeHeaderHeight || !_tracksExpanded || Math.Abs(point.Y - EventY) > Track / 2) return false;
        var hits = InView().Where(item => Math.Abs(X(item.DueTick) - point.X) <= 8).ToArray();
        if (hits.Length == 0) return false;
        LocateEvent(hits[0]); EventsPicked?.Invoke(hits);
        return true;
    }

    private void DrawEventMarkers(DrawingContext context, Rect lane)
    {
        if (!_tracksExpanded || EventY + 7 < TimeHeaderHeight || EventY - 7 > Bounds.Height) return;
        using (context.PushClip(lane))
        {
            if (_events.Count == 0)
            {
                Label(context, _totalEvents == 0 ? "暂无预约事件" : "无匹配事件", lane.Left + Pad, EventY - 7);
                return;
            }
            var visible = InView().ToArray();
            if (visible.Length == 0)
                Label(context, $"{_events.Count} 个匹配预约在视窗外 · 点击适合查看", lane.Left + Pad, EventY - 7);
            foreach (var item in visible) DrawEventMarker(context, item);
        }
    }

    private void DrawEventMarker(DrawingContext context, XyrScheduledEvent item)
    {
        double x = X(item.DueTick), y = EventY;
        var shape = new StreamGeometry();
        using (var g = shape.Open())
        {
            g.BeginFigure(new Point(x, y - 6), true); g.LineTo(new Point(x + 6, y));
            g.LineTo(new Point(x, y + 6)); g.LineTo(new Point(x - 6, y)); g.EndFigure(true);
        }
        var fill = _selectedEvent == item.Id ? EditorTheme.Accent : EditorTheme.TextSub;
        context.DrawGeometry(fill, new Pen(EditorTheme.PanelBg, 1), shape);
    }

    private static void DrawTrackGuide(DrawingContext context, double top, bool last)
    {
        var pen = new Pen(EditorTheme.Border, 1);
        context.DrawLine(pen, new Point(13, top), new Point(13, top + (last ? Track / 2 : Track)));
        context.DrawLine(pen, new Point(13, top + Track / 2), new Point(24, top + Track / 2));
    }
}