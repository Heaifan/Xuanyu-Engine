using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void RenderAnalysisBars(XylExperimentGroupStatistics[] groups, string output, WrapPanel tools)
    {
        int pages = Math.Max(1, (groups.Length + AnalysisBarsPerPage - 1) / AnalysisBarsPerPage);
        _analysisChartPage = Math.Clamp(_analysisChartPage, 0, pages - 1);
        if (pages > 1)
        {
            tools.Children.Add(ExperimentTool("上一页", EditorIconPaths.Previous, () => { _analysisChartPage--; RenderResults(); }));
            tools.Children.Add(AnalysisLabel($"{_analysisChartPage + 1} / {pages}"));
            tools.Children.Add(ExperimentTool("下一页", EditorIconPaths.Next, () => { _analysisChartPage++; RenderResults(); }));
        }
        var page = groups.Skip(_analysisChartPage * AnalysisBarsPerPage).Take(AnalysisBarsPerPage).ToArray();
        var means = page.Select(g => g.Numeric.FirstOrDefault(n => n.Name == output)).ToArray();
        var values = means.Select(n => n is null ? (double?)null : n.Mean).ToArray();
        var details = new StackPanel();
        details.Children.Add(AnalysisRow("260,80,80,100", ["实验组", "有效样本", "失败", "均值"], true));
        for (int i = 0; i < page.Length; i++)
            details.Children.Add(AnalysisRow("260,80,80,100", [AnalysisGroupName(page[i].CaseIndex, page[i].ObjectId),
                $"{means[i]?.Count ?? 0}", $"{page[i].Failed}", means[i] is { } n ? AnalysisNumber(n.Mean) : "—"]));
        var detailButton = new Button { Content = $"组明细 ({groups.Length})", Margin = new Thickness(EditorSpacing.Micro),
            Flyout = new Flyout { Content = new ScrollViewer { Content = details, MaxWidth = 560, MaxHeight = 340,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } } };
        TopToolRow.StyleButton(detailButton);
        tools.Children.Add(detailButton);
        var plot = new XylExperimentResultPlot(values, true, page.Select(g => $"#{g.CaseIndex + 1}").ToArray(),
            page.Select(g => AnalysisGroupName(g.CaseIndex, g.ObjectId)).ToArray(),
            colors: page.Select(g => ObjectInk(g.ObjectId)).ToArray());
        AddObjectLegend(tools, page.Select(g => (g.CaseIndex, g.ObjectId)));
        ShowAnalysisPlot($"{AnalysisOutputName(page[0].CaseIndex, output)} · 均值对照（跨组合描述性统计）", plot);
    }

    private void RenderAnalysisLines(XylExperimentResult result, Guid modelId, string output, WrapPanel tools)
    {
        var series = XylExperimentPlotSeries.Read(result, modelId, output).Where(s => IsObjectShown(s.ObjectId)).ToArray();
        int slots = series.Max(s => s.Values.Count);
        var inks = series.Select(s => ObjectInk(s.ObjectId)).ToArray();
        var values = new List<double?>(); var colors = new List<Avalonia.Media.IBrush>(); var details = new List<string>();
        for (int slot = 0; slot < slots; slot++)
            for (int g = 0; g < series.Length; g++)
            {
                var group = series[g];
                values.Add(slot < group.Values.Count ? group.Values[slot] : null);
                colors.Add(inks[g]); details.Add($"{AnalysisGroupName(group.CaseIndex, group.ObjectId)} · 样本 {slot + 1}");
            }
        AddObjectLegend(tools, series.Select(g => (g.CaseIndex, g.ObjectId)));
        ShowAnalysisPlot($"{AnalysisOutputName(series[0].CaseIndex, output)} · 多组样本对照",
            new XylExperimentResultPlot(values, false, details: details.ToArray(), colors: colors.ToArray(), seriesCount: series.Length),
            "横轴：各组样本序号（非物理时间） · 失败 / 缺失输出留空");
    }
}