using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed record XylExperimentHeatView(string[] XLabels, string[] YLabels,
    double[] Means, int GroupCount, double Minimum, double Maximum);

internal sealed partial class XylExperimentResultPlot
{
    private readonly XylExperimentHeatView? _heat;

    private Rect HeatRect(Rect plot, int index)
    {
        double width = plot.Width / (_heat!.XLabels.Length * _x.Span * _heat.GroupCount);
        double height = plot.Height / (_heat.YLabels.Length * _y.Span);
        return new Rect(X(plot, index) - width / 2, Y(plot, _values[index]!.Value) - height / 2, width, height);
    }

    private void DrawHeat(XylExperimentPlotPainter context, Rect plot)
    {
        for (int i = 0; i < _values.Count; i++)
        {
            var rect = HeatRect(plot, i);
            if (!rect.Intersects(plot)) continue;
            double t = _heat!.Maximum == _heat.Minimum ? .5 :
                Math.Clamp((_heat.Means[i] - _heat.Minimum) / (_heat.Maximum - _heat.Minimum), 0, 1);
            var fill = HeatInk(t);
            context.DrawRectangle(fill, new Pen(Ink(i), 1), rect);
        }
    }

    internal static IBrush HeatInk(double t) => new SolidColorBrush(Color.FromRgb(
        (byte)(237 - 181 * t), (byte)(244 - 169 * t), (byte)(226 - 121 * t)));

    private void DrawHeatAxes(XylExperimentPlotPainter context, Rect plot)
    {
        var grid = new Pen(XylExperimentPalette.GridLine, 1);
        context.DrawRectangle(null, grid, plot);
        var heat = _heat!;
        for (int i = 0; i < heat.XLabels.Length; i++)
        {
            double x = plot.X + _x.Fraction((i + .5) / heat.XLabels.Length) * plot.Width;
            double width = plot.Width / (heat.XLabels.Length * _x.Span);
            if (x < plot.X || x > plot.Right || i % Math.Max(1, (int)Math.Ceiling(65 / width)) != 0) continue;
            DrawCentered(context, heat.XLabels[i], x, plot.Bottom + 7);
        }
        for (int i = 0; i < heat.YLabels.Length; i++)
        {
            double y = Y(plot, i), height = plot.Height / (heat.YLabels.Length * _y.Span);
            if (y < plot.Y || y > plot.Bottom || i % Math.Max(1, (int)Math.Ceiling(22 / height)) != 0) continue;
            string value = heat.YLabels[i]; var text = Text(value); context.DrawText(value, text, new Point(Math.Max(0, plot.X - 8 - text.Width), y - 7));
        }
    }

    private int? HeatIndexAt(Rect plot, Point p)
    {
        for (int i = 0; i < _values.Count; i++) if (HeatRect(plot, i).Contains(p)) return i;
        return null;
    }

    private void DrawHeatInspection(DrawingContext context, Rect plot, int index)
    {
        var rect = HeatRect(plot, index); if (!rect.Intersects(plot)) return;
        var pen = new Pen(Ink(index), 2); context.DrawRectangle(null, pen, rect);
        double x = rect.Center.X, y = rect.Center.Y;
        if (_crosshair)
        {
            context.DrawLine(pen, new Point(x, plot.Y), new Point(x, plot.Bottom));
            context.DrawLine(pen, new Point(plot.X, y), new Point(plot.Right, y));
        }
        DrawReadout(context, plot, Math.Clamp(x, plot.X, plot.Right), index);
    }
}