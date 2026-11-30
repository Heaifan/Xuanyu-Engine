using System.Globalization;
using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCurveView
{
    private static readonly IBrush[] Colors = [new SolidColorBrush(Color.Parse("#BB534F")),
        new SolidColorBrush(Color.Parse("#36815B")), new SolidColorBrush(Color.Parse("#367ABF")),
        new SolidColorBrush(Color.Parse("#9060B0")), new SolidColorBrush(Color.Parse("#9C702A")), new SolidColorBrush(Color.Parse("#168B91"))];
    private static readonly IBrush Head = new SolidColorBrush(Color.Parse("#C66B31"));
    private static readonly Pen GridLine = new(new SolidColorBrush(Color.Parse("#DCE2E8")), 1);
    private static readonly Typeface CurveFont = new(new FontFamily("Microsoft YaHei UI"));

    public override void Render(DrawingContext context)
    {
        base.Render(context); context.FillRectangle(EditorTheme.PanelBg, new Rect(Bounds.Size));
        if (Bounds.Width < 100 || Bounds.Height < 85) return;
        DrawAxes(context);
        using (context.PushClip(Plot))
        {
            for (int i = 0; i < _series.Count; i++) DrawSeries(context, i);
            DrawSplineHandles(context);
            double x = Screen(_batchDrag is { } batch ? batch.Anchor + _batchDelta : _keyDrag is not null && _keyMoved ? _dragTarget.Seconds : _position, 0).X;
            if (x >= Plot.X && x <= Plot.Right)
                context.DrawLine(new Pen(Head, 1.5), new Point(x, Plot.Y), new Point(x, Plot.Bottom));
        }
        DrawLegend(context);
        if (_series.Count == 0) context.DrawText(Label("请选择动画通道", EditorTheme.TextSub), new Point(Plot.X + 12, Plot.Y + 10));
    }

    private void DrawAxes(DrawingContext context)
    {
        int ny = Math.Max(1, (int)(Plot.Height / 38));
        foreach (double t in RulerTimes())
        {
            double x = Screen(t, 0).X;
            context.DrawLine(GridLine, new Point(x, Plot.Y), new Point(x, Plot.Bottom));
            var label = Label(t.ToString("0.######", CultureInfo.InvariantCulture) + "s", EditorTheme.TextSub);
            context.DrawText(label, new Point(Math.Min(x - label.Width / 2, Bounds.Width - label.Width), Plot.Bottom + 4));
        }
        for (int i = 0; i <= ny; i++)
        {
            double y = Plot.Y + Plot.Height * i / ny;
            context.DrawLine(GridLine, new Point(Plot.X, y), new Point(Plot.Right, y));
            var label = Label(ValueAt(y).ToString("G4", CultureInfo.InvariantCulture), EditorTheme.TextSub);
            context.DrawText(label, new Point(Math.Max(0, Plot.X - label.Width - 5), y - label.Height / 2));
        }
    }
    private void DrawSeries(DrawingContext context, int index)
    {
        var entry = _series[index]; var series = DisplayCurve(entry); var brush = SeriesColor(entry);
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            var first = series.Points[0]; g.BeginFigure(Screen(first.Seconds, first.Value), false);
            foreach (var point in series.Points.Skip(1)) g.LineTo(Screen(point.Seconds, point.Value));
            g.EndFigure(false);
        }
        context.DrawGeometry(null, new Pen(brush, 1.7), geometry);
        for (int k = 0; k < series.Keys.Count; k++)
        {
            var key = series.Keys[k];
            var p = Screen(key.Seconds, key.Value);
            bool selected = IsDisplayedKeySelected(entry.Source, k, key.Seconds); double r = selected ? 8 : 7;
            var marker = new StreamGeometry();
            using (var g = marker.Open())
            { g.BeginFigure(new Point(p.X, p.Y - r), true); g.LineTo(new Point(p.X + r, p.Y));
              g.LineTo(new Point(p.X, p.Y + r)); g.LineTo(new Point(p.X - r, p.Y)); g.EndFigure(true); }
            context.DrawGeometry(selected ? Head : brush, new Pen(EditorTheme.PanelBg, 1), marker);
        }
    }
    private void DrawLegend(DrawingContext context)
    {
        double x = Plot.X;
        for (int i = 0; i < _series.Count; i++)
        {
            var entry = _series[i]; var brush = SeriesColor(entry);
            var text = Label($"{entry.Source + 1:D2} · {XyvAnimationPropertyLabel.Format(entry.Curve.Name)}", brush);
            if (x + text.Width > Bounds.Width - 100)
            { context.DrawText(Label($"+{_series.Count - i}", EditorTheme.TextSub), new Point(x, 6)); break; }
            context.DrawText(text, new Point(x, 6)); x += text.Width + 12;
        }
        var time = Label(_batchDrag is not null ? $"Δ {_batchDelta:+0.000;-0.000;0.000}s" :
            _keyDrag is not null && _keyMoved ?
            $"{_dragTarget.Seconds:0.000}s · {_dragTarget.Value:G5}" : _position.ToString("0.000", CultureInfo.InvariantCulture) + "s", Head);
        context.DrawText(time, new Point(Math.Max(0, Bounds.Width - time.Width - 12), 6));
    }
    private static IBrush SeriesColor(XyvDisplayedCurve entry) => Colors[(entry.Source + entry.Component * 2) % Colors.Length];
    private static FormattedText Label(string text, IBrush brush) => new(text,
        CultureInfo.InvariantCulture, FlowDirection.LeftToRight, CurveFont, 11, brush);
}