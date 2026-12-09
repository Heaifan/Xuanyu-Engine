using Avalonia;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot
{
    private readonly bool _histogram;
    private readonly IBrush[]? _colors;
    private readonly double[]? _scatterX;
    private readonly double _scatterMin, _scatterMax;
    private readonly XylExperimentNumericSummary?[]? _boxes;
    private readonly string[]? _readouts;

    private double BarWidth(Rect plot) => _histogram ? Slot(plot) / _seriesCount : Math.Min(48, Slot(plot) * .65);

    private IBrush Ink(int i) => _colors?[i] ?? (_bars ? XylExperimentPalette.Experiment.Accent : XylExperimentPalette.Object.Accent);

    private void DrawScatter(XylExperimentPlotPainter context, Rect plot)
    {
        var visible = new Dictionary<Point, List<IBrush>>();
        for (int i = 0; i < _values.Count; i++)
        {
            if (_values[i] is not double value) continue;
            var point = new Point(X(plot, i), Y(plot, value));
            if (!plot.Contains(point)) continue;
            if (!visible.TryGetValue(point, out var inks)) visible.Add(point, inks = []);
            var ink = Ink(i); if (!inks.Contains(ink)) inks.Add(ink);
        }
        foreach (var (point, inks) in visible)
            for (int i = 0; i < inks.Count; i++)
            {
                double radius = 3 + i * 2;
                context.DrawEllipse(i == 0 ? inks[i] : null, i == 0 ? null : new Pen(inks[i], 1.5), point, radius, radius);
            }
    }

    private void DrawScatterTicks(XylExperimentPlotPainter context, Rect plot)
    {
        int ticks = Math.Clamp((int)(plot.Width / 100), 1, 6);
        for (int i = 0; i <= ticks; i++)
        {
            double fraction = (double)i / ticks;
            double value = _scatterMin + (_scatterMax - _scatterMin) * _x.At(fraction);
            DrawCentered(context, value.ToString("G4"), plot.X + plot.Width * fraction, plot.Bottom + 7);
        }
    }

    private void DrawBoxes(XylExperimentPlotPainter context, Rect plot)
    {
        double half = Math.Min(24, Slot(plot) * 0.3);
        for (int i = FirstVisible; i <= LastVisible; i++)
        {
            if (_boxes![i] is not { } box) continue;
            double x = X(plot, i), high = Y(plot, box.Maximum), low = Y(plot, box.Minimum);
            double top = Y(plot, box.ThirdQuartile), bottom = Y(plot, box.FirstQuartile);
            double median = Y(plot, box.Median);
            var pen = new Pen(Ink(i), 1.5);
            context.DrawLine(pen, new Point(x, high), new Point(x, low));
            context.DrawLine(pen, new Point(x - half / 2, high), new Point(x + half / 2, high));
            context.DrawLine(pen, new Point(x - half / 2, low), new Point(x + half / 2, low));
            if (bottom > top) context.DrawRectangle(EditorTheme.PanelBg, pen, new Rect(x - half, top, half * 2, bottom - top));
            context.DrawLine(pen, new Point(x - half, median), new Point(x + half, median));
        }
    }

    private int? NearestScatter(Rect plot, Point p)
    {
        int? best = null;
        double distance = 12 * 12;
        for (int i = 0; i < _values.Count; i++)
        {
            if (_values[i] is not double value) continue;
            var point = new Point(X(plot, i), Y(plot, value));
            if (!plot.Contains(point)) continue;
            double dx = point.X - p.X, dy = point.Y - p.Y, d = dx * dx + dy * dy;
            if (d < distance) { distance = d; best = i; }
        }
        return best;
    }
}