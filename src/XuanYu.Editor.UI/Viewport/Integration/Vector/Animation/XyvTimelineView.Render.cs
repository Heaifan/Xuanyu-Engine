using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private static readonly Pen Line = new(EditorTheme.Border, 1);
    private static readonly IBrush Orange = new SolidColorBrush(Color.Parse("#C66B31"));
    private static readonly Pen Playhead = new(Orange, 1.5);
    private static readonly IBrush SelectedLane = new SolidColorBrush(Color.Parse("#D5E4F5"));
    private static readonly IBrush TrackFill = new SolidColorBrush(Color.Parse("#A3B1C0"));
    private static readonly Typeface Font = new(new FontFamily("Microsoft YaHei UI"));

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(EditorTheme.PanelBg, new Rect(Bounds.Size));
        for (int i = 0; i < _channels.Count; i++)
        {
            double y = Header + i * Lane;
            bool selected = i == _selected || _keys.Any(k => k.Row == i);
            if (i % 2 == 0) context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(0, y, Bounds.Width, Lane));
            if (selected)
            {
                context.FillRectangle(SelectedLane, new Rect(0, y, Names, Lane));
                context.FillRectangle(EditorTheme.Accent, new Rect(0, y, 3, Lane));
            }
            context.DrawLine(Line, new Point(0, y + Lane), new Point(Bounds.Width, y + Lane));
            using (context.PushClip(new Rect(0, y, Names - 4, Lane)))
                Label(context, $"{_channels[i].Target} · {_channels[i].Attribute}", 10, y + 5);
        }
        context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(0, 0, Bounds.Width, Header));
        Label(context, "动画通道", 10, 5);
        context.DrawLine(Line, new Point(Names, 0), new Point(Names, Bounds.Height));
        DrawRuler(context);
        for (int i = 0; i < _channels.Count; i++) DrawChannel(context, i);
        if (_boxing) context.DrawRectangle(new SolidColorBrush(Color.Parse("#282078DA")), new Pen(EditorTheme.Accent, 1, DashStyle.Dash), SelectionBox);
        double head = X(_dragging ? _dragAnchor + _dragDelta : _position);
        context.DrawLine(Playhead, new Point(head, 0), new Point(head, Bounds.Height));
        var marker = new StreamGeometry();
        using (var g = marker.Open())
        { g.BeginFigure(new Point(head - 5, Header - 9), true); g.LineTo(new Point(head + 5, Header - 9));
          g.LineTo(new Point(head, Header)); g.EndFigure(true); }
        context.DrawGeometry(Orange, null, marker);
        if (_dragging) DrawDragTime(context, head);
        if (_channels.Count == 0) Label(context, "暂无可求值动画 · 可在右侧源码中添加", Names + 12, Header + 6);
    }

    private void DrawRuler(DrawingContext context)
    {
        double target = _duration / Math.Max(1, Span / 80);
        double power = Math.Pow(10, Math.Floor(Math.Log10(target)));
        double scaled = target / power;
        double major = power * (scaled <= 1 ? 1 : scaled <= 2 ? 2 : scaled <= 5 ? 5 : 10);
        double minor = major / 5;
        int count = (int)Math.Floor(_duration / minor + 1e-9);
        for (int i = 0; i <= count; i++)
        {
            double t = Math.Min(_duration, i * minor), x = X(t);
            bool strong = i % 5 == 0;
            context.DrawLine(Line, new Point(x, Header - (strong ? 9 : 4)),
                new Point(x, strong ? Bounds.Height : Header));
            if (strong) RulerLabel(context, t, x);
        }
        context.DrawLine(Line, new Point(X(_duration), Header - 9), new Point(X(_duration), Bounds.Height));
        if (_duration - Math.Floor(_duration / major + 1e-9) * major >= major * .7)
            RulerLabel(context, _duration, X(_duration));
    }
    private void RulerLabel(DrawingContext context, double seconds, double x)
    {
        var text = new FormattedText(seconds.ToString("0.######", CultureInfo.InvariantCulture) + "s",
            CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Font, 11, EditorTheme.TextMain);
        context.DrawText(text, new Point(Math.Max(Names + 2, Math.Min(x + 3, Bounds.Width - text.Width - 3)), 3));
    }

    private void DrawChannel(DrawingContext context, int index)
    {
        var channel = _channels[index]; double y = Header + index * Lane + Lane / 2;
        double start = X(channel.Begin), end = X(Math.Min(channel.End, channel.CycleEnd));
        context.FillRectangle(TrackFill, new Rect(start, y - 7, Math.Max(0, end - start), 14));
        if (channel.End > channel.CycleEnd)
            context.DrawLine(new Pen(EditorTheme.Accent, 1, DashStyle.Dash), new Point(end, y), new Point(X(channel.End), y));
        for (int key = 0; key < channel.KeySeconds.Count; key++)
        {
            double x = X(channel.KeySeconds[key] + (_keys.Contains((index, key)) ? _dragDelta : 0));
            var geometry = new StreamGeometry();
            using (var g = geometry.Open())
            { g.BeginFigure(new Point(x, y - 5), true); g.LineTo(new Point(x + 5, y));
              g.LineTo(new Point(x, y + 5)); g.LineTo(new Point(x - 5, y)); g.EndFigure(true); }
            context.DrawGeometry(_keys.Contains((index, key)) ? Orange : EditorTheme.Accent, null, geometry);
        }
    }
    private static void Label(DrawingContext context, string text, double x, double y) => context.DrawText(
        new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Font, 11, EditorTheme.TextMain), new Point(x, y));
}