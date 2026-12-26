using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private int _scatterInput, _histogramBinChoice = 1;

    private void RenderScatter(XylExperimentResult result, Guid modelId, int caseIndex, string output, WrapPanel tools)
    {
        var models = _session.ResultState!.Models;
        var inputs = models[caseIndex % models.Length].Model.Parameters.Where(p => !p.DefaultValue.IsBoolean).ToArray();
        if (inputs.Length == 0) { _analysisChartBody.Content = AnalysisLabel("散点图需要至少一个数值输入参数。"); return; }
        _scatterInput = Math.Clamp(_scatterInput, 0, inputs.Length - 1);
        string LabelOf(XylModelParameter p) => string.IsNullOrWhiteSpace(p.Unit) ? p.Name : $"{p.Name} ({p.Unit})";
        tools.Children.Add(AnalysisLabel("横轴"));
        tools.Children.Add(AnalysisSelect(inputs.Select(LabelOf).ToArray(), _scatterInput, i => { _scatterInput = i; RenderResults(); }));
        var input = inputs[_scatterInput];
        var allPoints = XylExperimentDistribution.Scatter(result, modelId, input.Name, output);
        if (allPoints.Count == 0) { _analysisChartBody.Content = AnalysisLabel("没有同时包含有效输入和输出的样本。"); return; }
        var points = allPoints.Where(p => IsObjectShown(p.ObjectId)).ToArray();
        if (points.Length == 0) { _analysisChartBody.Content = AnalysisLabel("所选对象没有有效散点。"); return; }
        var colors = points.DistinctBy(p => p.CaseIndex).ToDictionary(g => g.CaseIndex, g => ObjectInk(g.ObjectId));
        AddObjectLegend(tools, points.Select(p => (p.CaseIndex, p.ObjectId)));
        var plot = new XylExperimentResultPlot(points.Select(p => (double?)p.Y).ToArray(), false,
            details: points.Select(p => $"{AnalysisGroupName(p.CaseIndex, p.ObjectId)} · 样本 {p.SampleIndex}").ToArray(),
            colors: points.Select(p => colors[p.CaseIndex]).ToArray(), scatterX: points.Select(p => p.X).ToArray(),
            readouts: points.Select(p => $"{input.Name} = {AnalysisNumber(p.X)}\n{output} = {AnalysisNumber(p.Y)}").ToArray());
        ShowAnalysisPlot($"{AnalysisOutputName(caseIndex, output)} / {LabelOf(input)}", plot,
            $"横轴：{LabelOf(input)} · 纵轴：{AnalysisOutputName(caseIndex, output)} · 仅有效样本");
    }

    private void RenderHistogram(XylExperimentResult result, Guid modelId, string output, WrapPanel tools)
    {
        var all = XylExperimentPlotSeries.Read(result, modelId, output);
        var series = all.Where(s => IsObjectShown(s.ObjectId)).ToArray();
        int[] counts = [5, 10, 20, 40];
        tools.Children.Add(AnalysisLabel("分箱"));
        tools.Children.Add(AnalysisSelect(counts.Select(n => n.ToString()).ToArray(), _histogramBinChoice,
            i => { _histogramBinChoice = i; RenderResults(); }));
        static IEnumerable<double> Present(XylExperimentPlotSeries s) => s.Values.OfType<double>();
        var edges = XylExperimentDistribution.BinEdges(all.SelectMany(Present), counts[_histogramBinChoice]);
        var bins = series.Select(s => XylExperimentDistribution.Histogram(Present(s), edges)).ToArray();
        var available = series.Select(s => Present(s).Any()).ToArray();
        var inks = series.Select(s => ObjectInk(s.ObjectId)).ToArray();
        if (edges.Count < 2 || !available.Any(v => v)) { _analysisChartBody.Content = AnalysisLabel("所选对象无有效输出。"); return; }
        double maximum = all.SelectMany(s => XylExperimentDistribution.Histogram(Present(s), edges)).Max(b => b.Count);
        var values = new List<double?>(); var labels = new List<string>(); var colors = new List<Avalonia.Media.IBrush>();
        var details = new List<string>(); var readouts = new List<string>();
        for (int i = 0; i < edges.Count - 1; i++)
            for (int j = 0; j < series.Length; j++)
            {
                var bin = bins[j][i]; values.Add(available[j] ? bin.Count : null);
                labels.Add(AnalysisNumber(bin.Lower + (bin.Upper - bin.Lower) / 2)); colors.Add(inks[j]);
                details.Add(AnalysisGroupName(series[j].CaseIndex, series[j].ObjectId));
                readouts.Add($"[{AnalysisNumber(bin.Lower)}, {AnalysisNumber(bin.Upper)}{(i == edges.Count - 2 ? "]" : ")")}\n" + (available[j] ? $"频数 = {bin.Count}" : "无有效输出"));
            }
        AddObjectLegend(tools, series.Select(g => (g.CaseIndex, g.ObjectId)));
        var plot = new XylExperimentResultPlot(values, true, labels.ToArray(), details.ToArray(), colors.ToArray(),
            readouts: readouts.ToArray(), barMaximum: maximum, seriesCount: series.Length);
        ShowAnalysisPlot($"{AnalysisOutputName(series[0].CaseIndex, output)} · 频数分布", plot,
            $"横轴：分箱中心 · 纵轴：频数 · 同箱并排 · 全部对象共享边界及纵轴上限 · 实际 {edges.Count - 1} 箱");
    }

    private void RenderBoxPlot(XylExperimentGroupStatistics[] groups, string output, WrapPanel tools)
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
        var boxes = page.Select(g => g.Numeric.FirstOrDefault(n => n.Name == output)).ToArray();
        AddObjectLegend(tools, page.Select(g => (g.CaseIndex, g.ObjectId)));
        var plot = new XylExperimentResultPlot(boxes.Select(b => b?.Median).ToArray(), false,
            page.Select(g => $"#{g.CaseIndex + 1}").ToArray(), page.Select(g => AnalysisGroupName(g.CaseIndex, g.ObjectId)).ToArray(),
            page.Select(g => ObjectInk(g.ObjectId)).ToArray(), boxes: boxes,
            readouts: boxes.Select(b => b is null ? "无有效输出" : $"n={b.Count} · 中位数={AnalysisNumber(b.Median)}\nQ1={AnalysisNumber(b.FirstQuartile)} · Q3={AnalysisNumber(b.ThirdQuartile)}\n最小={AnalysisNumber(b.Minimum)} · 最大={AnalysisNumber(b.Maximum)}").ToArray());
        ShowAnalysisPlot($"{AnalysisOutputName(page[0].CaseIndex, output)} · 五数概括", plot,
            "箱体：Q1～Q3 · 中线：中位数 · 须：实际最小值与最大值（非 Tukey 异常值规则）");
    }
}