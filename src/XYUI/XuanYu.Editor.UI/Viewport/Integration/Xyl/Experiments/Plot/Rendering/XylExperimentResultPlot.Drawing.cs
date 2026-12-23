using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot
{
    private void DrawAxes(XylExperimentPlotPainter context, Rect plot)
    {
        if (_heat is not null) { DrawHeatAxes(context, plot); return; }
        var grid = new Pen(XylExperimentPalette.GridLine, 1);
        int ticks = Math.Clamp((int)(plot.Height / 32), 1, 4);
        for (int i = 0; i <= ticks; i++)
        {
            double y = plot.Bottom - plot.Height * i / ticks;
            context.DrawLine(grid, new Point(plot.X, y), new Point(plot.Right, y));
            string value = ValueAt((double)i / ticks).ToString("G4"); var text = Text(value);
            context.DrawText(value, text, new Point(Math.Max(0, plot.X - 8 - text.Width), y - 7));
        }
        context.DrawLine(grid, new Point(plot.X, plot.Y), new Point(plot.X, plot.Bottom));
        if (_scatterX is not null) { DrawScatterTicks(context, plot); return; }
        int stride = Math.Max(1, (int)Math.Ceiling((_bars && !_histogram ? 36 : 65) / Slot(plot)));
        int first = FirstVisible / _seriesCount, last = LastVisible / _seriesCount;
        for (int slot = first; slot <= last; slot += stride)
        {
            double x = plot.X + _x.Fraction((slot + .5) / SlotCount) * plot.Width;
            if (x >= plot.X && x <= plot.Right) DrawCentered(context, AxisLabel(slot * _seriesCount), x, plot.Bottom + 7);
        }
    }

    private double Slot(Rect plot) => plot.Width / (SlotCount * _x.Span);

    private void DrawBars(XylExperimentPlotPainter context, Rect plot)
    {
        double width = BarWidth(plot), baseline = Y(plot, 0);
        context.DrawLine(new Pen(EditorTheme.TextSub, 1), new Point(plot.X, baseline), new Point(plot.Right, baseline));
        for (int i = FirstVisible; i <= LastVisible; i++)
        {
            if (_values[i] is not double value) continue;
            double x = X(plot, i), y = Y(plot, value);
            if (value == 0)
                context.DrawLine(new Pen(Ink(i), 2), new Point(x - width / 2, y), new Point(x + width / 2, y));
            else context.DrawRectangle(Ink(i), _histogram ? new Pen(EditorTheme.PanelBg, 1) : null,
                new Rect(x - width / 2, Math.Min(y, baseline), width, Math.Abs(y - baseline)));
        }
    }

    private void DrawSamples(XylExperimentPlotPainter context, Rect plot)
    {
        var pen = new Pen(Ink(0), 1.5);
        Point? previous = null;
        int first = Math.Max(0, FirstVisible - 1), last = Math.Min(_values.Count - 1, LastVisible + 1);
        for (int i = first; i <= last; i++)
        {
            if (_values[i] is not double value) { previous = null; continue; }
            var point = new Point(X(plot, i), Y(plot, value));
            if (previous is Point p) context.DrawLine(pen, p, point);
            bool isolated = (i == 0 || !_values[i - 1].HasValue) && (i == _values.Count - 1 || !_values[i + 1].HasValue);
            if (Slot(plot) >= 7 || isolated)
                context.DrawEllipse(Ink(i), null, point, 2.5, 2.5);
            previous = point;
        }
    }
}