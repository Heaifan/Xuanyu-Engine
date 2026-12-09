using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace XuanYu.Editor.UI;

internal sealed record XylExperimentPlotLegend(string Label, IBrush Ink);

internal sealed partial class XylExperimentResultPlot
{
    internal void WriteExport(string extension, Stream output, string title, XylExperimentPlotLegend[] legend)
    {
        if (!TryPlot(out _) || !_hasValues) throw new InvalidOperationException("请先展开结果区域并选择有效图表。");
        int header = ExportHeaderHeight(legend);
        var size = new PixelSize((int)Math.Ceiling(Bounds.Width), (int)Math.Ceiling(Bounds.Height + header));
        if (extension == ".svg")
        {
            var ns = XylExperimentPlotPainter.Svg;
            var root = new XElement(ns + "svg", new XAttribute("width", size.Width), new XAttribute("height", size.Height),
                new XAttribute("viewBox", $"0 0 {size.Width} {size.Height}"), new XElement(ns + "title", title),
                new XElement(ns + "desc", string.Join(" · ", legend.Select(l => l.Label))));
            DrawExport(new XylExperimentPlotPainter(root), title, legend, header, size);
            root.Save(output); return;
        }
        using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
        using (var context = bitmap.CreateDrawingContext())
            DrawExport(new XylExperimentPlotPainter(context), title, legend, header, size);
        bitmap.Save(output, PngBitmapEncoderOptions.Default);
    }

    private int ExportHeaderHeight(XylExperimentPlotLegend[] legend) => 30 + 20 * legend.Length + (_heat is null ? 0 : 24);

    private void DrawExport(XylExperimentPlotPainter painter, string title, XylExperimentPlotLegend[] legend, int header, PixelSize size)
    {
        painter.DrawRectangle(EditorTheme.PanelBg, null, new Rect(0, 0, size.Width, size.Height));
        painter.Clip(new Rect(0, 0, size.Width, header), () =>
        {
            DrawText(painter, title, new Point(8, 7));
            for (int i = 0; i < legend.Length; i++)
            {
                double y = 26 + i * 20;
                painter.DrawRectangle(legend[i].Ink, null, new Rect(9, y + 2, 11, 11));
                DrawText(painter, legend[i].Label, new Point(26, y));
            }
            if (_heat is { } heat)
                DrawText(painter, $"色阶：浅 {heat.Minimum:G6} → 深 {heat.Maximum:G6} · 空白无样本", new Point(8, header - 21));
        });
        painter.OffsetY = header;
        painter.Clip(new Rect(Bounds.Size), () => DrawChart(painter));
    }
}