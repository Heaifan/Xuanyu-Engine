using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorTimelineView
{
    private const double Track = EditorTimelineChrome.TrackHeight;
    private static readonly Pen LaneLine = new(EditorTheme.Border, 1);
    private static readonly Typeface LaneFont = new(EditorFontStyles.Ui);

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(EditorTheme.PanelBg, new Rect(Bounds.Size));
        if (Bounds.Width <= Names + 2 * Pad || Bounds.Height <= TimeHeaderHeight) return;
        var header = new Rect(Names, 0, Bounds.Width - Names, TimeHeaderHeight);
        var lane = new Rect(Names, TimeHeaderHeight, header.Width, Bounds.Height - TimeHeaderHeight);
        _trackOffset = Math.Min(_trackOffset, MaxTrackOffset);
        DrawTracks(context, lane);
        var major = _window.RulerTicks(WidthForTime).ToArray();
        DrawTimeGrid(context, lane, major.Select(X));
        using (context.PushClip(lane))
        { DrawEventMarkers(context, lane); DrawMechanismMarkers(context); }
        DrawTimeHeader(context, header, major.Select(t => (X(t), _window.SecondsLabel(t))),
            _window.MinorRulerTicks(WidthForTime).Select(X));
        if (_window.LiveTick != _window.CursorTick)
            DrawTimeCursor(context, header, Bounds.Height, X(_window.LiveTick), null, reference: true);
        DrawTimeCursor(context, header, Bounds.Height, X(_window.CursorTick),
            _window.SecondsLabel(_window.CursorTick, precise: true));
    }

    private void DrawTracks(DrawingContext context, Rect lane)
    {
        string history = _historyStart is long first
            ? $"历史 / 快照 · {_window.SecondsLabel(first, precise: true)}–{_window.SecondsLabel(_window.LiveTick, precise: true)}" : "历史 / 快照";
        string[] names = ["模拟时间", "已推进区间", "预约事件", history, $"机制执行 ({_mechanismTracks.Length})", .. _mechanismTracks.Select(t => t.Name)];
        context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(0, 0, Names, TimeHeaderHeight));
        Label(context, "模拟轨道", 10, 7);
        using (context.PushClip(new Rect(0, lane.Top, Bounds.Width, lane.Height)))
        for (int i = 0; i < TrackCount; i++)
        {
            double top = RowTop(i);
            if (top + Track <= lane.Top) continue;
            if (top >= Bounds.Height) break;
            DrawTrackRow(context, new Rect(0, top, Bounds.Width, Track), i is 0 or 4, i % 2 == 0);
            if (i == 0) DrawTrackChevron(context, top + Track / 2, _tracksExpanded, 0);
            else if (i == 4) DrawTrackChevron(context, top + Track / 2, _mechanismsExpanded, 15);
            else DrawTrackGuide(context, top, i == TrackCount - 1);
            using (context.PushClip(new Rect(0, top, Names, Track)))
                Label(context, names[i], i == 0 ? 26 : i >= 4 ? 43 : 28, top + 6);
        }
        if (_tracksExpanded)
        using (context.PushClip(lane))
        {
            double start = Math.Clamp(X(0), lane.Left, lane.Right);
            double end = Math.Clamp(X(_window.LiveTick), lane.Left, lane.Right);
            if (end > start) context.FillRectangle(EditorTheme.AccentSoft,
                new Rect(start, RowTop(1) + 5, end - start, Track - 10));
            DrawHistory(context, lane);
        }
        context.DrawLine(LaneLine, new Point(Names, 0), new Point(Names, Bounds.Height));
    }

    private void DrawTrackChevron(DrawingContext context, double y, bool expanded, double offset)
    {
        var pen = new Pen(EditorTheme.TextSub, 1.3);
        var a = expanded ? new Point(offset + 9, y - 2) : new Point(offset + 11, y - 4);
        var b = expanded ? new Point(offset + 13, y + 2) : new Point(offset + 15, y);
        var c = expanded ? new Point(offset + 17, y - 2) : new Point(offset + 11, y + 4);
        context.DrawLine(pen, a, b); context.DrawLine(pen, b, c);
    }

    private static void Label(DrawingContext context, string value, double x, double y) =>
        context.DrawText(new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            LaneFont, EditorFontStyles.Caption, EditorTheme.TextSub), new Point(x, y));
}
