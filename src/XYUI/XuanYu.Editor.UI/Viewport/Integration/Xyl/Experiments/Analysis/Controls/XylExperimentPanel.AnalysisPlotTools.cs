using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control BuildPlotTools(string title, XylExperimentResultPlot plot)
    {
        var row = AnalysisLine();
        row.Children.Add(AnalysisLabel(title));
        var smaller = AnalysisButton("", false, () => { plot.ZoomCenter(1.2); plot.Focus(); });
        var larger = AnalysisButton("", false, () => { plot.ZoomCenter(1 / 1.2); plot.Focus(); });
        smaller.Content = EditorIconGlyphs.Create(EditorIconPaths.Minus, 14, EditorTheme.TextSub);
        larger.Content = EditorIconGlyphs.Create(EditorIconPaths.Add, 14, EditorTheme.TextSub);
        EditorToolStyles.TrackGlyph(smaller); EditorToolStyles.TrackGlyph(larger);
        var reset = AnalysisButton("复位", false, () => { plot.ResetView(); plot.Focus(); });
        var crosshair = AnalysisButton("准线：开", false, plot.ToggleCrosshair);
        crosshair.Click += (_, _) =>
        { crosshair.Content = plot.Crosshair ? "准线：开" : "准线：关"; plot.Focus(); };
        ToolTip.SetTip(smaller, "缩小横轴"); ToolTip.SetTip(larger, "放大横轴");
        Avalonia.Automation.AutomationProperties.SetName(smaller, "缩小横轴");
        Avalonia.Automation.AutomationProperties.SetName(larger, "放大横轴");
        ToolTip.SetTip(reset, "恢复完整图表（Home / 双击绘图区）");
        ToolTip.SetTip(crosshair, "显示或隐藏十字准线，读数仍可查看");
        row.Children.Add(smaller); row.Children.Add(larger); row.Children.Add(reset); row.Children.Add(crosshair);
        var legend = _plotExportLegend;
        row.Children.Add(AnalysisButton("导出图", false, () => ExportExperimentPlot(title, plot, legend)));
        var help = EditorIconGlyphs.Create(EditorIconPaths.Info, 14, EditorTheme.TextSub);
        help.IsHitTestVisible = true;
        ToolTip.SetTip(help, "悬停读数 · 单击锁定/解锁 · 滚轮横向缩放 · Shift+滚轮纵向缩放（非柱状/直方图）\n左键拖动平移 · Shift+左键框选放大 · Esc 取消/解锁 · Home 复位\n焦点在图表时：+/− 缩放，←/→ 平移");
        row.Children.Add(help);
        return row;
    }
}