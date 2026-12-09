using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot
{
    private readonly int _seriesCount;
    private int SlotCount => _values.Count / _seriesCount;
    private double SlotPosition(int i) => i / _seriesCount + (_bars && _seriesCount > 1
        ? (i % _seriesCount + .5) / _seriesCount : .5);

    private void DrawMultiLines(XylExperimentPlotPainter context, Rect plot)
    {
        int first = Math.Max(0, (int)Math.Floor(_x.Start * SlotCount) - 1);
        int last = Math.Min(SlotCount - 1, (int)Math.Ceiling(_x.End * SlotCount));
        for (int g = 0; g < _seriesCount; g++)
        {
            Point? previous = null; var pen = new Pen(Ink(g), 1.5);
            for (int slot = first; slot <= last; slot++)
            {
                int i = slot * _seriesCount + g;
                if (_values[i] is not double value) { previous = null; continue; }
                var point = new Point(X(plot, i), Y(plot, value));
                if (previous is Point p) context.DrawLine(pen, p, point);
                bool isolated = (slot == 0 || !_values[i - _seriesCount].HasValue) &&
                    (slot == SlotCount - 1 || !_values[i + _seriesCount].HasValue);
                if (Slot(plot) >= 7 || isolated) context.DrawEllipse(Ink(i), null, point, 2.5, 2.5);
                previous = point;
            }
        }
    }

    private int? MultiIndexAt(Rect plot, Point p)
    {
        double at = _x.At((p.X - plot.X) / plot.Width) * SlotCount;
        int slot = Math.Clamp((int)Math.Floor(at), 0, SlotCount - 1);
        int first = slot * _seriesCount;
        if (_bars) return first + Math.Clamp((int)Math.Floor((at - slot) * _seriesCount), 0, _seriesCount - 1);
        int? best = null; double distance = double.PositiveInfinity;
        for (int i = first; i < first + _seriesCount; i++)
        {
            if (_values[i] is not double v) continue;
            double y = Y(plot, v); if (y < plot.Y || y > plot.Bottom) continue;
            double d = Math.Abs(y - p.Y);
            if (d < distance) { distance = d; best = i; }
        }
        return best;
    }
}