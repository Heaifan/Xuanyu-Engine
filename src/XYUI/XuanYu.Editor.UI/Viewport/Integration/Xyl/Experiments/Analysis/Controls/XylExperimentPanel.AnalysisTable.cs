using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private const int AnalysisGroupsPerPage = 20;
    private void RenderAnalysisTable(StackPanel tools, XylExperimentStatisticsResult report)
    {
        int pages = Math.Max(1, (report.Groups.Count + AnalysisGroupsPerPage - 1) / AnalysisGroupsPerPage);
        _analysisPage = Math.Clamp(_analysisPage, 0, pages - 1);
        var options = AnalysisLine();
        options.Children.Add(AnalysisButton("按对象 / 模型", !_analysisSplit,
            () => { _analysisSplit = false; _analysisPage = 0; RenderResults(); }));
        options.Children.Add(AnalysisButton("按参数组合", _analysisSplit,
            () => { _analysisSplit = true; _analysisPage = 0; RenderResults(); }));
        options.Children.Add(ExperimentTool("上一页", EditorIconPaths.Previous, () => { _analysisPage--; RenderResults(); }));
        options.Children.Add(AnalysisLabel($"{_analysisPage + 1} / {pages} · {report.Groups.Count} 组"));
        options.Children.Add(ExperimentTool("下一页", EditorIconPaths.Next, () => { _analysisPage++; RenderResults(); }));
        tools.Children.Add(options);
        if (report.Groups.Count == 0) { _results.Children.Add(AnalysisLabel("尚无已完成样本。")); return; }
        var groups = report.Groups.Skip(_analysisPage * AnalysisGroupsPerPage).Take(AnalysisGroupsPerPage).ToArray();
        _results.Children.Add(AnalysisLabel(_analysisSplit ? "按组合：仅汇总同一组合的重复样本。" : "按对象 / 模型：跨参数组合的描述性汇总。"));
        RenderAnalysisCounts(groups);
        RenderAnalysisNumbers(groups);
        RenderAnalysisBooleans(groups);
    }

    private void RenderAnalysisCounts(XylExperimentGroupStatistics[] groups)
    {
        const string widths = "300,80,80,80,80";
        _results.Children.Add(AnalysisLabel("样本执行汇总"));
        _results.Children.Add(AnalysisRow(widths, ["实验组", "组合", "完成", "成功", "失败"], true));
        foreach (var g in groups)
            _results.Children.Add(AnalysisRow(widths, [AnalysisGroupName(g.CaseIndex, g.ObjectId),
                AnalysisCombination(g), $"{g.Completed}", $"{g.Succeeded}", $"{g.Failed}"]));
    }

    private void RenderAnalysisNumbers(XylExperimentGroupStatistics[] groups)
    {
        const string widths = "300,80,160,72,100,100,100,100,100,100,100";
        _results.Children.Add(AnalysisLabel("数值输出 · 总体标准差"));
        _results.Children.Add(AnalysisRow(widths, ["实验组", "组合", "输出", "样本数", "最小", "最大", "均值", "中位数", "Q1", "Q3", "标准差"], true));
        foreach (var g in groups)
            foreach (var n in g.Numeric)
                _results.Children.Add(AnalysisRow(widths, [AnalysisGroupName(g.CaseIndex, g.ObjectId),
                    AnalysisCombination(g), AnalysisOutputName(g.CaseIndex, n.Name), $"{n.Count}",
                    AnalysisNumber(n.Minimum), AnalysisNumber(n.Maximum), AnalysisNumber(n.Mean),
                    AnalysisNumber(n.Median), AnalysisNumber(n.FirstQuartile), AnalysisNumber(n.ThirdQuartile),
                    AnalysisNumber(n.PopulationStandardDeviation)]));
        if (!groups.Any(g => g.Numeric.Count > 0)) _results.Children.Add(AnalysisLabel("本页没有成功的数值输出。"));
    }

    private void RenderAnalysisBooleans(XylExperimentGroupStatistics[] groups)
    {
        const string widths = "300,80,160,72,80,80,100";
        _results.Children.Add(AnalysisLabel("布尔输出"));
        _results.Children.Add(AnalysisRow(widths, ["实验组", "组合", "输出", "样本数", "真", "假", "真值占比"], true));
        foreach (var g in groups)
            foreach (var b in g.Boolean)
                _results.Children.Add(AnalysisRow(widths, [AnalysisGroupName(g.CaseIndex, g.ObjectId),
                    AnalysisCombination(g), AnalysisOutputName(g.CaseIndex, b.Name), $"{b.Count}",
                    $"{b.TrueCount}", $"{b.FalseCount}", b.TrueRatio.ToString("P2")]));
        if (!groups.Any(g => g.Boolean.Count > 0)) _results.Children.Add(AnalysisLabel("本页没有成功的布尔输出。"));
    }

    private static string AnalysisCombination(XylExperimentGroupStatistics group) =>
        group.CombinationIndex is int index ? $"{index + 1}" : "全部";

    private static Control AnalysisRow(string widths, string[] values, bool header = false)
    {
        var row = new Grid { ColumnDefinitions = new(widths), MinHeight = 28 };
        for (int i = 0; i < values.Length; i++)
        {
            var label = AnalysisLabel(values[i]); label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.TextWrapping = TextWrapping.NoWrap; ToolTip.SetTip(label, values[i]);
            if (header) label.FontWeight = FontWeight.SemiBold;
            Place(row, new Border { Child = label, BorderBrush = XylExperimentPalette.GridLine,
                BorderThickness = new Thickness(0, 0, 1, 1), Background = header
                    ? XylExperimentPalette.Experiment.Header : EditorTheme.PanelBg }, 0, i);
        }
        return row;
    }
}