using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private static readonly Pen Line = new(new SolidColorBrush(Color.Parse("#CFD5DC")), 1);
    private static readonly IBrush Orange = new SolidColorBrush(Color.Parse("#C66B31"));
    private static readonly Pen Playhead = new(Orange, 1.5);
    private static readonly IBrush SelectedLane = new SolidColorBrush(Color.Parse("#D5E4F5"));
    private static readonly IBrush TrackFill = new SolidColorBrush(Color.Parse("#A3B1C0"));
    private static readonly IBrush GroupFill = new SolidColorBrush(Color.Parse("#E9EDF0"));
    private static readonly IBrush LaneFill = new SolidColorBrush(Color.Parse("#F6F7F9"));
    private static readonly IBrush TimeFill = new SolidColorBrush(Color.Parse("#F1F3F6"));
    private static readonly IBrush SummaryFill = new SolidColorBrush(Color.Parse("#8996A7"));
    private static readonly IBrush KeyFill = new SolidColorBrush(Color.Parse("#427FC5"));
    private static readonly Typeface Font = new(new FontFamily("Microsoft YaHei UI"));

    public override void Render(DrawingContext context)
    {
        base.Render(context); context.FillRectangle(EditorTheme.PanelBg, new Rect(Bounds.Size));
        double width = Math.Max(0, Bounds.Width - Names - 4);
        if (!_namesOnly && width > 0 && Bounds.Height > Header)
            context.DrawRectangle(TimeFill, null, new Rect(Names, Header, width, Bounds.Height - Header), 4, 4);
        DrawNames(context);
        if (!_namesOnly)
        using (context.PushClip(new Rect(Names, 0, Math.Max(0, Bounds.Width - Names), Bounds.Height)))
        {
            DrawRuler(context);
            for (int i = FirstDrawRow; i < EndDrawRow; i++)
                if (_rows[i].IsGroup) DrawSummary(context, _rows[i], i); else DrawChannel(context, _rows[i].ChannelIndex, i);
            if (_boxing) context.DrawRectangle(new SolidColorBrush(Color.Parse("#282078DA")), new Pen(EditorTheme.Accent, 1, DashStyle.Dash), SelectionBox);
            if (_channels.Count == 0) Label(context, "暂无可求值动画 · 可在右侧源码中添加", Names + 12, Header + 6);
            DrawRulerHeader(context);
            DrawPlayhead(context);
        }
        context.FillRectangle(EditorTheme.PanelBg, new Rect(0, _scrollY, Names, Header));
        Label(context, "动画通道", 10, _scrollY + 6);
    }
    private void DrawNames(DrawingContext context)
    {
        for (int i = FirstDrawRow; i < EndDrawRow; i++)
        {
            var row = _rows[i]; double y = Header + i * Lane;
            bool selected = !row.IsGroup && (row.ChannelIndex == _selected || _nameSelection.Contains(row.ChannelIndex) || _keys.Any(k => k.Row == row.ChannelIndex));
            var brush = selected ? SelectedLane : row.IsGroup ? GroupFill : LaneFill;
            context.DrawRectangle(brush, null, new Rect(4, y + 1, Names - 8, Lane - 2), 4, 4);
            if (selected) context.FillRectangle(EditorTheme.Accent, new Rect(4, y + 3, 3, Lane - 6));
            using (context.PushClip(new Rect(4, y, Names - EyeWidth - 8, Lane))) DrawName(context, row, y);
            DrawEye(context, row, y);
        }
    }
    private void DrawChannel(DrawingContext context, int index, int visible)
    {
        if (!TrackVisible(index)) return;
        var c = _channels[index]; double y = Y(visible);
        double start = X(c.Begin), end = X(Math.Min(c.End, c.CycleEnd));
        context.FillRectangle(TrackFill, new Rect(start, y - 5, Math.Max(0, end - start), 10));
        if (c.End > c.CycleEnd)
            context.DrawLine(new Pen(EditorTheme.Accent, 1, DashStyle.Dash), new Point(end, y), new Point(X(c.End), y));
        for (int k = 0; k < c.KeySeconds.Count; k++)
        {
            bool selected = _keys.Contains((index, k));
            DrawDiamond(context, X(c.KeySeconds[k] + (selected ? _dragDelta : 0)), y, KeyRadius, selected ? Orange : KeyFill);
        }
    }
    private static void DrawDiamond(DrawingContext context, double x, double y, double size, IBrush fill)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        { g.BeginFigure(new Point(x, y - size), true); g.LineTo(new Point(x + size, y));
          g.LineTo(new Point(x, y + size)); g.LineTo(new Point(x - size, y)); g.EndFigure(true); }
        context.DrawGeometry(fill, null, geometry);
    }
    private static FormattedText MakeText(string text, double size = 12, bool bold = false) => new(
        text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        bold ? new Typeface(Font.FontFamily, FontStyle.Normal, FontWeight.SemiBold) : Font, size, EditorTheme.TextMain);
    private static void Label(DrawingContext context, string text, double x, double y) =>
        context.DrawText(MakeText(text), new Point(x, y));
}