using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot : Control
{
    private readonly IReadOnlyList<double?> _values;
    private readonly bool _bars;
    private readonly string[]? _labels, _details;
    private readonly bool _hasValues;
    private readonly double _min, _max;
    private XylExperimentPlotRange _x = XylExperimentPlotRange.Full, _y = XylExperimentPlotRange.Full;
    private bool _crosshair = true;
    private int? _hover, _pinned;
    private double MinXSpan => _heat is not null ? 1d / _heat.XLabels.Length : _scatterX is not null ? 0.01 : 1d / Math.Max(1, SlotCount);
    private double MinYSpan => _heat is null ? .01 : 1d / _heat.YLabels.Length;

    internal XylExperimentResultPlot(IReadOnlyList<double?> values, bool bars, string[]? labels = null,
        string[]? details = null, IBrush[]? colors = null, double[]? scatterX = null,
        XylExperimentNumericSummary?[]? boxes = null, string[]? readouts = null, double? barMaximum = null,
        int seriesCount = 1, XylExperimentHeatView? heat = null)
    {
        _seriesCount = seriesCount; _heat = heat;
        _values = values; _bars = bars; _labels = labels; _details = details;
        _histogram = barMaximum.HasValue; _colors = colors; _scatterX = scatterX; _boxes = boxes; _readouts = readouts;
        (_hasValues, _min, _max) = ReadExtent(boxes is null ? values : boxes
            .Where(b => b is not null).SelectMany(b => new double?[] { b!.Minimum, b!.Maximum }).ToArray(), bars);
        if (barMaximum is double maximum) _max = Math.Max(_max, maximum);
        if (scatterX is not null) (_, _scatterMin, _scatterMax) = ReadExtent(scatterX.Select(v => (double?)v).ToArray(), false);
        if (heat is not null) { _scatterMin = -.5; _scatterMax = heat.XLabels.Length - .5; _min = -.5; _max = heat.YLabels.Length - .5; }
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        ClipToBounds = true; Focusable = true;
        Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Micro);
        SizeChanged += (_, _) => InvalidateVisual();
        WireInteraction();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (DrawChart(new XylExperimentPlotPainter(context)) is not Rect plot) return;
        using (context.PushClip(plot)) { DrawInspection(context, plot); DrawSelection(context, plot); }
    }

    private Rect? DrawChart(XylExperimentPlotPainter context)
    {
        context.DrawRectangle(EditorTheme.PanelBg, null, new Rect(Bounds.Size));
        if (!TryPlot(out var plot)) { DrawText(context, "请扩大结果区域", new Point(8, 8)); return null; }
        if (!_hasValues) { DrawText(context, "本组没有有效数值", new Point(90, 30)); return null; }
        DrawAxes(context, plot);
        context.Clip(plot, () =>
        {
            if (_heat is not null) DrawHeat(context, plot);
            else if (_seriesCount > 1 && !_bars) DrawMultiLines(context, plot);
            else if (_scatterX is not null) DrawScatter(context, plot);
            else if (_boxes is not null) DrawBoxes(context, plot);
            else if (_bars) DrawBars(context, plot); else DrawSamples(context, plot);
        });
        return plot;
    }

    private bool TryPlot(out Rect plot)
    {
        bool fits = Bounds.Width >= 150 && Bounds.Height >= 65;
        plot = fits ? new Rect(68, 14, Bounds.Width - 88, Bounds.Height - 42) : default;
        return fits;
    }

    private static (bool HasValues, double Min, double Max) ReadExtent(IReadOnlyList<double?> values, bool bars)
    {
        var present = values.Where(v => v.HasValue).Select(v => v!.Value).ToArray();
        if (present.Length == 0) return (false, 0, 1);
        double min = present.Min(), max = present.Max();
        if (bars) { min = Math.Min(0, min); max = Math.Max(0, max); }
        if (min == max)
        { double pad = Math.Max(1, Math.Abs(min) * 0.05); min -= pad; max += pad; }
        return (true, min, max);
    }

    private double X(Rect plot, int index) => plot.X + _x.Fraction(_scatterX is null
        ? SlotPosition(index) / SlotCount : (_scatterX[index] - _scatterMin) / (_scatterMax - _scatterMin)) * plot.Width;
    private double Y(Rect plot, double value) => plot.Bottom - _y.Fraction((value - _min) / (_max - _min)) * plot.Height;
    private double ValueAt(double fraction) => _min + (_max - _min) * _y.At(fraction);
    private int FirstVisible => Math.Clamp((int)Math.Floor(_x.Start * _values.Count), 0, _values.Count - 1);
    private int LastVisible => Math.Clamp((int)Math.Ceiling(_x.End * _values.Count) - 1, 0, _values.Count - 1);
    private string AxisLabel(int i) => _labels?[i] ?? (i / _seriesCount + 1).ToString(CultureInfo.CurrentCulture);
    private static FormattedText Text(string value) => new(value, CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight, new Typeface(EditorFontStyles.Ui), 12, EditorTheme.TextMain);
    private static void DrawText(XylExperimentPlotPainter context, string value, Point point) => context.DrawText(value, Text(value), point);
    private static void DrawCentered(XylExperimentPlotPainter context, string value, double x, double y)
    { var text = Text(value); context.DrawText(value, text, new Point(x - text.Width / 2, y)); }
}