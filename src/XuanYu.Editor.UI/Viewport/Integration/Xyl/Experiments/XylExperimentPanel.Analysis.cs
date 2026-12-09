using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private int _analysisMode, _analysisPage, _analysisChartPage;
    private int _analysisModel, _analysisOutput, _analysisChart, _analysisCase;
    private bool _analysisSplit;
    private XylExperimentResult? _analysisResult;
    private XylExperimentStatisticsResult? _analysisCases, _analysisCombinations;

    private ScrollViewer _analysisRawBody = null!;
    private readonly ContentControl _analysisChartBody = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
        IsVisible = false
    };

    private Control BuildAnalysisBody()
    {
        _analysisRawBody = ScrollBody(_results, true);
        return new Grid { ClipToBounds = true, Children = { _analysisRawBody, _analysisChartBody } };
    }

    private void RenderResults()
    {
        var result = _session.Result;
        if (!ReferenceEquals(result, _analysisResult)) ResetAnalysis(result);
        bool charts = result is not null && _session.ResultState is not null && _analysisMode == 2;
        _analysisRawBody.IsVisible = !charts;
        _analysisChartBody.IsVisible = charts;
        _analysisChartBody.Content = null;
        if (result is null || _session.ResultState is null)
        { RenderRawResults(); _resultTools.Content = HistoryButton(); return; }
        if (_analysisMode == 0) RenderRawResults();
        else { _results.Children.Clear(); _resultTools.Content = null; }
        var previous = _resultTools.Content as Control;
        _resultTools.Content = null;
        var tools = new StackPanel { Spacing = 2 };
        var tabs = AnalysisLine();
        string[] names = ["原始数据", "统计汇总", "统计图表"];
        for (int i = 0; i < names.Length; i++)
        {
            int mode = i;
            tabs.Children.Add(AnalysisButton(names[i], _analysisMode == i,
                () => { _analysisMode = mode; RenderResults(); }));
        }
        tabs.Children.Add(HistoryButton());
        tabs.Children.Add(AnalysisButton("报告 / 数据", false, ExportExperimentReport));
        tabs.Children.Add(AnalysisButton("复制 CSV", false, CopyExperimentCsv));
        tools.Children.Add(tabs);
        if (previous is not null) tools.Children.Add(previous);
        if (_analysisMode != 0) RenderAnalysis(result, tools, tabs);
        _resultTools.Content = tools;
    }

    private void ResetAnalysis(XylExperimentResult? result)
    {
        _analysisResult = result; _analysisCases = null; _analysisCombinations = null;
        _analysisPage = _analysisChartPage = _analysisModel = _analysisOutput = _analysisCase = 0;
        if (result is null) { _analysisMode = _analysisChart = 0; _analysisSplit = false; }
    }

    private void RenderAnalysis(XylExperimentResult result, StackPanel tools, WrapPanel tabs)
    {
        var report = _analysisCases ??= XylExperimentStatistics.Calculate(result);
        var summary = _analysisMode == 2 ? tabs : AnalysisLine();
        summary.Children.Add(AnalysisLabel($"完成 {report.Completed}/{report.PlannedRuns} · 成功 {report.Succeeded} · 失败 {report.Failed} · 种子 {report.Seed}"));
        if (report.Cancelled) summary.Children.Add(AnalysisLabel("已取消 · 仅统计已完成样本"));
        if (_session.ResultIsStale)
        { var stale = AnalysisLabel("旧配置结果"); stale.Foreground = XylExperimentPalette.Warning; summary.Children.Add(stale); }
        if (_analysisMode != 2) tools.Children.Add(summary);
        if (_analysisMode == 1) RenderAnalysisTable(tools, _analysisSplit
            ? _analysisCombinations ??= XylExperimentStatistics.Calculate(result, true) : report);
        else RenderAnalysisCharts(result, report, tools);
    }

    private static WrapPanel AnalysisLine() => new() { Orientation = Orientation.Horizontal,
        Margin = new Thickness(5, 1) };

    private static TextBlock AnalysisLabel(string text) => new() { Text = text, FontSize = 13,
        Foreground = EditorTheme.TextMain, Margin = new Thickness(5, 3),
        VerticalAlignment = VerticalAlignment.Center };

    private static Button AnalysisButton(string text, bool selected, Action action)
    {
        var button = ButtonFor(text, action); button.Margin = new Thickness(2);
        button.Padding = new Thickness(9, 3); button.MinHeight = 28;
        if (selected) { button.Background = XylExperimentPalette.Experiment.Header;
            button.Foreground = XylExperimentPalette.Experiment.Accent;
            button.BorderBrush = XylExperimentPalette.Experiment.Accent; }
        return button;
    }

    private string AnalysisGroupName(int caseIndex, Guid? objectId)
    {
        var state = _session.ResultState!;
        string obj = state.Objects.FirstOrDefault(o => o.Object.Id == objectId)?.Object.Name ?? "无对象";
        // Matrix 按对象外层、模型内层排列；用运行时快照而非当前材料命名。
        return $"#{caseIndex + 1} · {obj} / {AnalysisModelName(caseIndex)}";
    }

    private string AnalysisModelName(int caseIndex) =>
        _session.ResultState!.Models[caseIndex % _session.ResultState!.Models.Length].Name;

    private string AnalysisOutputName(int caseIndex, string name)
    {
        var models = _session.ResultState!.Models;
        foreach (var port in models[caseIndex % models.Length].Model.OutputPorts)
            if (port.Name == name && !string.IsNullOrWhiteSpace(port.Unit)) return $"{name} ({port.Unit})";
        return name;
    }

    private static string AnalysisNumber(double value) => value.ToString("G6");
}