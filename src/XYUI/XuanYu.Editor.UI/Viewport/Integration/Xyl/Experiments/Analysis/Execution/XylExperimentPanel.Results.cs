using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Layout;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private const int PageSize = 50;
    private void RenderRawResults()
    {
        _results.Children.Clear(); _resultTools.Content = null;
        if (_session.Result is not { } result || _session.ResultState is not { } state)
        { _results.Children.Add(new Border { Margin = new Thickness(EditorSpacing.Md), Padding = new Thickness(EditorSpacing.Lg),
            Background = XylExperimentPalette.Zebra, Child = Label("尚无实验结果 · 添加对象和模型后点击运行。\n如需调整输入，可展开模型卡片内的输入设置。") }); return; }
        int pages = Math.Max(1, (result.Samples.Count + PageSize - 1) / PageSize);
        _page = Math.Clamp(_page, 0, pages - 1);
        var bar = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro), ColumnSpacing = EditorSpacing.Sm };
        var summary = Line();
        var success = Label($"成功 {result.Samples.Count(s => s.Succeeded)}"); success.Foreground = XylExperimentPalette.Experiment.Accent;
        var failure = Label($"失败 {result.Samples.Count(s => !s.Succeeded)}");
        if (result.Samples.Any(s => !s.Succeeded)) failure.Foreground = XylExperimentPalette.Error;
        success.FontWeight = FontWeight.SemiBold; failure.FontWeight = FontWeight.SemiBold;
        summary.Children.Add(success); summary.Children.Add(failure); summary.Children.Add(Label($"种子 {result.Seed}"));
        if (_session.ResultIsStale) { var stale = Label("旧配置结果"); stale.Foreground = XylExperimentPalette.Warning; summary.Children.Add(stale); }
        var pagesBar = Line();
        pagesBar.Children.Add(ExperimentTool("上一页", EditorIconPaths.Previous, () => { _page--; RenderResults(); }));
        pagesBar.Children.Add(Label($"{_page + 1} / {pages}"));
        pagesBar.Children.Add(ExperimentTool("下一页", EditorIconPaths.Next, () => { _page++; RenderResults(); }));
        Place(bar, summary, 0, 0); Place(bar, pagesBar, 0, 1); _resultTools.Content = bar;
        var samples = result.Samples.Skip(_page * PageSize).Take(PageSize).ToArray();
        var inputs = state.Models.SelectMany(m => m.Model.Parameters.Select(p => p.Name)).Distinct().ToArray();
        var outputs = state.Models.SelectMany(m => m.Model.OutputPorts.Select(p => p.Name)).Distinct().ToArray();
        string[] titles = ["序号", "对象", "模型", "组合", "重复", ..inputs.Select(n => "入 · " + n), ..outputs.Select(n => "出 · " + n), "诊断"];
        _results.Children.Add(ResultRow(titles, inputs.Length, true, false, false));
        int number = _page * PageSize;
        foreach (var s in samples)
        {
            string name = state.Objects.FirstOrDefault(o => o.Object.Id == s.ObjectId)?.Object.Name ?? "—";
            string model = state.Models.First(m => m.InstanceId == s.ModelId).Name;
            string[] values = [(++number).ToString(), name, model, (s.CombinationIndex + 1).ToString(), (s.RepeatIndex + 1).ToString(),
                ..inputs.Select(n => ReadValue(s.Inputs, n)), ..outputs.Select(n => ReadValue(s.Outputs, n)), s.Error ?? "成功"];
            _results.Children.Add(ResultRow(values, inputs.Length, false, number % 2 == 0, s.Succeeded));
        }
    }
    private static string ReadValue(IReadOnlyDictionary<string, XylValue>? values, string key) =>
        values is not null && values.TryGetValue(key, out var value) ? XylEditRow.FormatValue(value) : "—";
    private static Control ResultRow(string[] values, int inputs, bool header, bool alternate, bool succeeded)
    {
        var columns = string.Join(",", Enumerable.Range(0, values.Length).Select(i => i == values.Length - 1 ? "210" :
            i == 0 ? "52" : i is 3 or 4 ? "62" : i is 1 or 2 ? "126" : "110"));
        var row = new Grid { ColumnDefinitions = new(columns), MinHeight = header ? 29 : 25 };
        for (int i = 0; i < values.Length; i++)
        {
            var label = Label(values[i]); label.TextWrapping = TextWrapping.NoWrap; label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.Foreground = ResultInk(i, values.Length, inputs, header, succeeded);
            if (header || i > 4 + inputs && i < values.Length - 1) label.FontWeight = FontWeight.SemiBold;
            ToolTip.SetTip(label, values[i]);
            var cell = new Border { Child = label, Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Xs), BorderBrush = XylExperimentPalette.GridLine,
                BorderThickness = new Thickness(0, 0, 1, 0) };
            if (header && i >= 5 && i < values.Length - 1)
                cell.Background = i < 5 + inputs ? XylExperimentPalette.Object.Header : XylExperimentPalette.Experiment.Header;
            Place(row, cell, 0, i);
        }
        return new Border { Child = row, Background = header || alternate ? XylExperimentPalette.Zebra : EditorTheme.PanelBg,
            BorderBrush = XylExperimentPalette.GridLine, BorderThickness = new Thickness(0, 0, 0, 1) };
    }
    private static IBrush ResultInk(int column, int count, int inputs, bool header, bool succeeded)
    {
        if (column == 1) return XylExperimentPalette.Object.Accent;
        if (column == 2) return XylExperimentPalette.Model.Accent;
        if (column == count - 1 && !header) return succeeded ? XylExperimentPalette.Experiment.Accent : XylExperimentPalette.Error;
        if (column >= 5 && column < count - 1) return column < 5 + inputs ? XylExperimentPalette.Object.Accent : XylExperimentPalette.Experiment.Accent;
        return header ? EditorTheme.TextSub : EditorTheme.TextMain;
    }
}