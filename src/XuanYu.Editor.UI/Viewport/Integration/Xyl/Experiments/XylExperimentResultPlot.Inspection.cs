using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot
{
    private void DrawInspection(DrawingContext context, Rect plot)
    {
        if (_drag is not null && _moved) return;
        if ((_pinned ?? _hover) is not int index) return;
        if (_heat is not null) { DrawHeatInspection(context, plot, index); return; }
        double x = X(plot, index);
        if (x < plot.X || x > plot.Right) return;
        var accent = Ink(index);
        var pen = new Pen(accent, 1);
        if (_crosshair) context.DrawLine(pen, new Point(x, plot.Y), new Point(x, plot.Bottom));
        if (_values[index] is double value)
        {
            double y = Y(plot, value);
            if (y >= plot.Y && y <= plot.Bottom)
            {
                if (_crosshair) context.DrawLine(pen, new Point(plot.X, y), new Point(plot.Right, y));
                if (_bars)
                {
                    double baseline = Y(plot, 0), width = BarWidth(plot);
                    if (value != 0) context.DrawRectangle(null, new Pen(EditorTheme.TextMain, 1.5),
                        new Rect(x - width / 2, Math.Min(y, baseline), width, Math.Abs(y - baseline)));
                }
                context.DrawEllipse(EditorTheme.PanelBg, new Pen(accent, 2), new Point(x, y), 4, 4);
            }
        }
        DrawReadout(context, plot, x, index);
    }

    private void DrawReadout(DrawingContext context, Rect plot, double x, int index)
    {
        string name = _details?[index] ?? (_bars ? AxisLabel(index) : $"样本 {index + 1}");
        string value = _readouts?[index] ?? (_values[index] is double v ? v.ToString("G8") : "无有效输出");
        if (_pinned.HasValue) value += " · 已锁定";
        double limit = Math.Min(360, plot.Width - 10);
        if (limit < 55 || plot.Height < 42) return;
        var lines = (name + "\n" + value).Split('\n').Select(v => FitReadout(v, limit - 12)).ToArray();
        int count = Math.Min(lines.Length, Math.Max(1, (int)((plot.Height - 8) / 17)));
        double width = lines.Take(count).Max(t => t.Width) + 12;
        double left = x + 10 + width <= plot.Right ? x + 10 : x - width - 10;
        left = Math.Clamp(left, plot.X, plot.Right - width);
        double top = plot.Y + 2;
        context.DrawRectangle(EditorTheme.PanelBg, new Pen(XylExperimentPalette.GridLine, 1), new Rect(left, top, width, count * 17 + 6));
        for (int i = 0; i < count; i++) context.DrawText(lines[i], new Point(left + 6, top + 3 + i * 17));
    }

    private static FormattedText FitReadout(string value, double width)
    {
        var text = Text(value);
        if (text.Width <= width) return text;
        for (int i = value.Length - 1; i > 0; i--)
        {
            text = Text(value[..i] + "…");
            if (text.Width <= width) return text;
        }
        return Text("…");
    }

    private void DrawSelection(DrawingContext context, Rect plot)
    {
        if (_drag is null || !_box || !_moved) return;
        double left = Math.Clamp(Math.Min(_start.X, _current.X), plot.X, plot.Right);
        double right = Math.Clamp(Math.Max(_start.X, _current.X), plot.X, plot.Right);
        double top = _bars ? plot.Y : Math.Clamp(Math.Min(_start.Y, _current.Y), plot.Y, plot.Bottom);
        double bottom = _bars ? plot.Bottom : Math.Clamp(Math.Max(_start.Y, _current.Y), plot.Y, plot.Bottom);
        context.DrawRectangle(new SolidColorBrush(Color.FromArgb(45, 39, 134, 107)),
            new Pen(XylExperimentPalette.Experiment.Accent, 1), new Rect(left, top, right - left, bottom - top));
    }
}