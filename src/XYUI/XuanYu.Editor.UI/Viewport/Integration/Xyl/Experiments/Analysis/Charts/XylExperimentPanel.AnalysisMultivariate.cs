using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private XylModelParameter[] AnalysisNumericInputs(int caseIndex)
    {
        var models = _session.ResultState!.Models;
        return models[caseIndex % models.Length].Model.Parameters.Where(p => !p.DefaultValue.IsBoolean).ToArray();
    }

    private void RenderHeatmap(XylExperimentResult result, Guid modelId, int caseIndex, string output, WrapPanel tools)
    {
        var inputs = AnalysisNumericInputs(caseIndex);
        if (inputs.Length < 2) { _analysisChartBody.Content = AnalysisLabel($"当前模型只有 {inputs.Length} 个数值输入，双变量热力图至少需要两个。请切换至多输入模型。"); return; }
        _scatterInput = Math.Clamp(_scatterInput, 0, inputs.Length - 1);
        _analysisCase = Math.Clamp(_analysisCase, 0, inputs.Length - 2);
        var yChoices = inputs.Where((_, i) => i != _scatterInput).ToArray();
        tools.Children.Add(AnalysisLabel("横轴"));
        tools.Children.Add(AnalysisSelect(inputs.Select(p => p.Name).ToArray(), _scatterInput, i => { _scatterInput = i; _analysisCase = 0; RenderResults(); }));
        tools.Children.Add(AnalysisLabel("纵轴"));
        tools.Children.Add(AnalysisSelect(yChoices.Select(p => p.Name).ToArray(), _analysisCase, i => { _analysisCase = i; RenderResults(); }));
        string x = inputs[_scatterInput].Name, y = yChoices[_analysisCase].Name;
        var map = XylExperimentMultivariate.Heatmap(result, modelId, x, y, output);
        var all = map.Cells;
        var cells = all.Where(c => IsObjectShown(c.ObjectId)).ToArray();
        if (cells.Length == 0) { _analysisChartBody.Content = AnalysisLabel("所选对象没有有效热力图数据。"); return; }
        var xs = map.XValues; var ys = map.YValues;
        var groups = result.Samples.Where(s => s.ModelId == modelId && IsObjectShown(s.ObjectId))
            .Select(s => (s.CaseIndex, s.ObjectId)).Distinct().ToArray();
        var groupIndex = groups.Select((g, i) => (g.CaseIndex, i)).ToDictionary(g => g.CaseIndex, g => g.i);
        double min = all.Min(c => c.Mean), max = all.Max(c => c.Mean);
        var heat = new XylExperimentHeatView(xs.Select(AnalysisNumber).ToArray(), ys.Select(AnalysisNumber).ToArray(),
            cells.Select(c => c.Mean).ToArray(), groups.Length, min, max);
        var inks = groups.ToDictionary(g => g.CaseIndex, g => ObjectInk(g.ObjectId));
        var plot = new XylExperimentResultPlot(cells.Select(c => (double?)Array.BinarySearch(ys, c.Y)).ToArray(), false,
            details: cells.Select(c => AnalysisGroupName(c.CaseIndex, c.ObjectId)).ToArray(),
            colors: cells.Select(c => inks[c.CaseIndex]).ToArray(),
            scatterX: cells.Select(c => Array.BinarySearch(xs, c.X) - .5 + (groupIndex[c.CaseIndex] + .5) / groups.Length).ToArray(),
            readouts: cells.Select(c => $"{x}={AnalysisNumber(c.X)} · {y}={AnalysisNumber(c.Y)}\n{output} 均值={AnalysisNumber(c.Mean)} · n={c.Count}").ToArray(), heat: heat);
        AddObjectLegend(tools, groups);
        AddHeatScale(tools, min, max);
        string note = xs.Length < 2 || ys.Length < 2 ? " · 至少一个轴只有一个取值" : "";
        if (min == max) note += " · 有效输出均值全部相同";
        ShowAnalysisPlot($"{output} · {x} × {y} · 均值", plot,
            $"横轴 {x} · 纵轴 {y} · 离散值等距 · 浅 {AnalysisNumber(min)} → 深 {AnalysisNumber(max)} · 边框区分对象 · 空白无样本{note}");
    }

    private static void AddHeatScale(WrapPanel tools, double min, double max)
    {
        var bar = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = EditorSpacing.Micro,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        bar.Children.Add(AnalysisLabel(AnalysisNumber(min)));
        for (int i = 0; i <= 5; i++) bar.Children.Add(new Border { Width = 12, Height = 10,
            Background = XylExperimentResultPlot.HeatInk(i / 5d) });
        bar.Children.Add(AnalysisLabel(AnalysisNumber(max))); tools.Children.Add(bar);
    }

    private void RenderCorrelations(XylExperimentResult result, Guid modelId, int caseIndex, string output, WrapPanel tools)
    {
        var inputs = AnalysisNumericInputs(caseIndex);
        if (inputs.Length == 0) { _analysisChartBody.Content = AnalysisLabel("相关性分析需要数值输入参数。"); return; }
        var values = XylExperimentMultivariate.Correlations(result, modelId, inputs.Select(p => p.Name), output)
            .Where(c => IsObjectShown(c.ObjectId)).ToArray();
        AddObjectLegend(tools, values.Select(c => (c.CaseIndex, c.ObjectId)));
        var body = new StackPanel { Spacing = EditorSpacing.Micro };
        body.Children.Add(AnalysisLabel($"{output} · Pearson 线性相关（按实验组独立计算）"));
        body.Children.Add(AnalysisRow("250,140,80,100", ["实验组", "输入参数", "有效配对", "相关系数 r"], true));
        foreach (var c in values)
            body.Children.Add(AnalysisRow("250,140,80,100", [AnalysisGroupName(c.CaseIndex, c.ObjectId), c.Input,
                c.Count.ToString(), c.Coefficient is double r ? AnalysisNumber(r) : "—"]));
        body.Children.Add(AnalysisLabel("r ∈ [-1,1]；常量或不足两个有效配对时无定义。相关不代表因果。"));
        _analysisChartBody.Content = ScrollBody(body, true);
    }
}