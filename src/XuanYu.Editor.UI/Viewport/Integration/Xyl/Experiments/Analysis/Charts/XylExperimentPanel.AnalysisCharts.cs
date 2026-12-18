using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using XuanYu.Core.Xyl;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private const int AnalysisBarsPerPage = 12;
    private void RenderAnalysisCharts(XylExperimentResult result, XylExperimentStatisticsResult report, StackPanel tools)
    {
        var models = report.Groups.GroupBy(g => g.ModelId)
            .Where(g => g.Any(c => c.Numeric.Count > 0)).ToArray();
        if (models.Length == 0) { _analysisChartBody.Content = AnalysisLabel("没有成功的数值输出，无法绘制图表。布尔结果请查看统计汇总。"); return; }
        _analysisModel = Math.Clamp(_analysisModel, 0, models.Length - 1);
        var model = models[_analysisModel];
        var outputs = model.SelectMany(g => g.Numeric).Select(n => n.Name).Distinct(StringComparer.Ordinal).ToArray();
        _analysisOutput = Math.Clamp(_analysisOutput, 0, outputs.Length - 1);
        string output = outputs[_analysisOutput];
        var first = model.First();
        var row = AnalysisLine();
        row.Children.Add(AnalysisLabel("模型"));
        row.Children.Add(AnalysisSelect(models.Select(g => AnalysisModelName(g.First().CaseIndex)).ToArray(), _analysisModel,
            i => { _analysisModel = i; _analysisOutput = _analysisChartPage = _scatterInput = _analysisCase = 0; RenderResults(); }));
        row.Children.Add(AnalysisLabel("输出"));
        row.Children.Add(AnalysisSelect(outputs.Select(n => AnalysisOutputName(first.CaseIndex, n)).ToArray(), _analysisOutput,
            i => { _analysisOutput = i; _analysisChartPage = 0; RenderResults(); }));
        string[] kinds = ["均值柱状图", "样本折线图", "散点图", "直方图", "箱线图", "双变量热力图", "相关性分析"];
        row.Children.Add(AnalysisLabel("图表"));
        row.Children.Add(AnalysisSelect(kinds, _analysisChart, i => { _analysisChart = i; _analysisChartPage = 0; RenderResults(); }));
        tools.Children.Add(row);
        var groups = model.ToArray();
        AddObjectSelection(result, groups, row);
        var selected = groups.Where(g => IsObjectShown(g.ObjectId)).ToArray();
        if (selected.Length == 0) { _analysisChartBody.Content = AnalysisLabel("请至少勾选一个对象。"); return; }
        switch (_analysisChart)
        {
            case 0: RenderAnalysisBars(selected, output, row); break;
            case 1: RenderAnalysisLines(result, model.Key, output, row); break;
            case 2: RenderScatter(result, model.Key, first.CaseIndex, output, row); break;
            case 3: RenderHistogram(result, model.Key, output, row); break;
            case 4: RenderBoxPlot(selected, output, row); break;
            case 5: RenderHeatmap(result, model.Key, first.CaseIndex, output, row); break;
            case 6: RenderCorrelations(result, model.Key, first.CaseIndex, output, row); break;
        }
    }

    private void ShowAnalysisPlot(string title, XylExperimentResultPlot plot, string? footnote = null)
    {
        var body = new Grid { RowDefinitions = new("Auto,*,Auto"), ClipToBounds = true };
        Place(body, BuildPlotTools(title, plot), 0, 0);
        Place(body, plot, 1, 0);
        if (footnote is not null) Place(body, AnalysisLabel(footnote), 2, 0);
        _analysisChartBody.Content = body;
    }

    private static ComboBox AnalysisSelect(string[] labels, int selected, Action<int> change)
    {
        var box = new ComboBox { ItemsSource = labels, SelectedIndex = selected, MinWidth = 135,
            MaxWidth = 320, FontSize = 13, MinHeight = 28, Margin = new Thickness(2) };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0 && box.SelectedIndex != selected) change(box.SelectedIndex); };
        return box;
    }
}