using Avalonia;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorTimelineView
{
    private long? _historyStart;
    private IReadOnlyList<XyrScheduledEvent> _historyEvents = [];
    private double HistoryY => TimeHeaderHeight + 3.5 * Track;

    public void SetHistoryStart(long? tick)
    {
        if (_historyStart == tick) return;
        _historyStart = tick; InvalidateVisual();
    }

    public void SetHistoryEvents(IReadOnlyList<XyrScheduledEvent> items)
    { _historyEvents = items; InvalidateVisual(); }

    private void DrawHistory(DrawingContext context, Rect lane)
    {
        if (_historyStart is not long first)
        { Label(context, "暂无可恢复历史", lane.Left + Pad, HistoryY - 8); return; }
        double start = Math.Clamp(X(first), lane.Left, lane.Right);
        double end = Math.Clamp(X(_window.LiveTick), lane.Left, lane.Right);
        if (end > start) context.FillRectangle(EditorTheme.AccentSoft,
            new Rect(start, HistoryY - 9, end - start, 18));
        foreach (var item in _historyEvents)
        {
            if (item.DueTick < first || item.DueTick < _window.Start || item.DueTick > _window.Start + _window.Span) continue;
            double x = X(item.DueTick);
            context.DrawEllipse(EditorTheme.TextSub, null, new Rect(x - 3, HistoryY - 3, 6, 6));
        }
    }
}