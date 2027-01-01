using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly StackPanel _resultRows = new() { Margin = new Thickness(EditorSpacing.Sm, 0, EditorSpacing.Sm, EditorSpacing.Xs) };
    private readonly Dictionary<string, string> _graphValues = new(StringComparer.Ordinal);
    private Control BuildResults()
    {
        var body = new Grid { RowDefinitions = new("Auto,*") };
        var status = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(EditorSpacing.Micro, EditorSpacing.Micro) };
        var calculate = GraphButton("计算", Evaluate);
        calculate.Foreground = calculate.BorderBrush = XylExperimentPalette.Experiment.Accent;
        Place(status, _result, 0, 0); Place(status, calculate, 0, 1);
        Place(body, new Border { Child = status, BorderBrush = XylExperimentPalette.GridLine,
            BorderThickness = new Thickness(0, 0, 0, 1) }, 0, 0);
        Place(body, new ScrollViewer { Content = _resultRows, HorizontalContentAlignment = HorizontalAlignment.Stretch }, 1, 0);
        return XylWorkspaceVisuals.Pane("计算预览 / 诊断", "Types/data", body, XylExperimentPalette.Experiment);
    }
    private void ClearResults()
    {
        _graphValues.Clear(); _resultRows.Children.Clear();
        _result.Foreground = EditorTheme.TextSub; _result.Text = "待计算 · 自动预览";
        SchedulePreview();
    }
    private void ShowResultError(string text)
    {
        _previewTimer?.Stop(); _graphValues.Clear(); _resultRows.Children.Clear(); ShowOperationError(text);
    }
    private void ShowOperationError(string text)
    {
        _result.Foreground = EditorTheme.Error; _result.Text = "诊断 · " + text;
    }
    private void ShowResults(XylModelTraceResult trace)
    {
        var model = _session.Definition; _resultRows.Children.Clear(); _graphValues.Clear();
        _result.Foreground = XylExperimentPalette.Experiment.Accent;
        _result.Text = $"计算通过  ·  输入 {model.Inputs.Count}  ·  公式 {model.Formulas.Count}  ·  输出 {trace.Values.Count}";
        AddResultRow("变量", "数值", "单位", "类别", null);
        var rows = new List<(string Name, string Value, string Unit, string Type, XylMathNodeKind Kind)>();
        foreach (var input in model.Inputs)
        {
            string value = XylEditRow.FormatValue(input.DefaultValue); _graphValues[input.Name] = value;
            rows.Add((input.Name, value, input.Unit, model.Outputs.Contains(input.Name) ? "输入 / 输出" : "输入",
                model.Outputs.Contains(input.Name) ? XylMathNodeKind.Output : XylMathNodeKind.Input));
        }
        var kinds = _graph.Nodes.Where(n => n.Kind != XylMathNodeKind.Output).ToDictionary(n => n.Name, n => n.Kind, StringComparer.Ordinal);
        foreach (var item in trace.Outputs)
        {
            string value = XylEditRow.FormatValue(item.Trace.Value!.Value); _graphValues[item.OutputName] = value;
            var formula = model.Formulas.Single(f => f.Name == item.OutputName);
            bool output = model.Outputs.Contains(formula.Name);
            var kind = kinds[formula.Name];
            rows.Add((formula.Name, value, formula.Unit, output ? "输出" : kind == XylMathNodeKind.Reference ? "引用" : "中间",
                output ? XylMathNodeKind.Output : kind));
        }
        foreach (var row in rows.OrderByDescending(r => r.Kind == XylMathNodeKind.Output))
            AddResultRow(row.Name, row.Value, row.Unit, row.Type, row.Kind);
    }
    private void AddResultRow(string name, string value, string unit, string type, XylMathNodeKind? kind)
    {
        bool header = kind is null, output = kind == XylMathNodeKind.Output;
        var row = new Grid { ColumnDefinitions = new("1.1*,1*,0.7*,92"), ColumnSpacing = EditorSpacing.Md, MinHeight = 24 };
        string[] cells = [name, value, unit.Length == 0 ? "—" : unit, type];
        for (int i = 0; i < cells.Length; i++)
        {
            var text = new TextBlock { Text = cells[i], FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(EditorSpacing.Sm, 0), VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = i == 1 ? TextAlignment.Right : TextAlignment.Left,
                FontWeight = header || output && i < 2 ? FontWeight.SemiBold : FontWeight.Normal,
                Foreground = i == 3 && kind is { } k ? XylMathNodePalette.For(k).Accent : i >= 2 ? EditorTheme.TextSub : EditorTheme.TextMain };
            ToolTip.SetTip(text, cells[i]); Place(row, text, 0, i);
        }
        _resultRows.Children.Add(new Border { Child = row, Background = header ? XylExperimentPalette.Experiment.Header :
            output ? XylMathNodePalette.For(XylMathNodeKind.Output).Header :
            _resultRows.Children.Count % 2 == 0 ? XylExperimentPalette.Zebra : EditorTheme.PanelBg,
            BorderBrush = XylExperimentPalette.GridLine, BorderThickness = new Thickness(0, 0, 0, 1) });
    }
}