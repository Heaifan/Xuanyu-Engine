using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly TextBox _mathName = new(), _mathDescription = new();
    private readonly StackPanel _inputRows = new(), _formulaRows = new(), _referenceRows = new();
    private readonly WrapPanel _outputRows = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 0) };
    private readonly List<XylEditRow> _inputs = [], _formulas = [];
    private readonly Dictionary<XylEditRow, string> _rowNames = [];
    private bool _formDraft;

    private Control BuildTable()
    {
        _table.MinWidth = 676;
        var info = new Grid { ColumnDefinitions = new("200,*"), ColumnSpacing = 8, Margin = new Thickness(8) };
        Place(info, _mathName, 0, 0); Place(info, _mathDescription, 0, 1);
        _mathName.PlaceholderText = "模型名称"; _mathDescription.PlaceholderText = "描述（可选）";
        _mathName.BorderBrush = _mathDescription.BorderBrush = XylExperimentPalette.Model.Border;
        _mathName.TextChanged += (_, _) => ApplyTable(); _mathDescription.TextChanged += (_, _) => ApplyTable();
        BindRoot(_mathName, "name"); BindRoot(_mathDescription, "description");
        _table.Children.Add(XylWorkspaceVisuals.Pane("模型信息", "Types/code", info, XylExperimentPalette.Model));
        _table.Children.Add(RowSection("输入参数", _inputRows, false, () => AddRow(false)));
        _table.Children.Add(RowSection("自由公式", _formulaRows, true, () => AddRow(true)));
        _table.Children.Add(XylWorkspaceVisuals.Pane("模型引用", "Types/code", _referenceRows, XylWorkspaceVisuals.Math(XylMathNodeKind.Reference)));
        _table.Children.Add(XylWorkspaceVisuals.Pane("输出 · 选择公开变量", "Types/data", _outputRows, XylWorkspaceVisuals.Math(XylMathNodeKind.Output)));
        return new ScrollViewer { Content = _table, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
    }
    private Control RowSection(string title, StackPanel rows, bool formula, Action add)
    {
        var colors = XylWorkspaceVisuals.Math(formula ? XylMathNodeKind.Formula : XylMathNodeKind.Input);
        var button = EditorPropertyChoices.Button(formula ? "+ 公式" : "+ 参数", title, () => Run(add));
        button.Foreground = colors.Accent; button.BorderBrush = colors.Accent;
        var body = new StackPanel { Children = { XylEditRow.Header(formula), rows } };
        return XylWorkspaceVisuals.Pane(title, formula ? "Types/code" : "Types/data", body, colors, button);
    }
    private void RefreshTable()
    {
        _syncing = true;
        try
        {
            var model = _session.Definition;
            _selectedRow = null; _selectedField = null;
            _mathName.Text = model.Name; _mathDescription.Text = model.Description;
            _inputRows.Children.Clear(); _formulaRows.Children.Clear(); _inputs.Clear(); _formulas.Clear(); _rowNames.Clear();
            foreach (var p in model.Inputs) CreateRow(false, p.Name, XylEditRow.FormatValue(p.DefaultValue), p.Unit, p.Description, null);
            foreach (var f in model.Formulas) CreateRow(true, f.Name, f.Expression, f.Unit, f.Description, f.IsBoolean);
            _referenceRows.Children.Clear();
            foreach (var (alias, id) in model.References)
                _referenceRows.Children.Add(new TextBlock { Text = alias + "  ·  " + id.ToString("D"), Margin = new Thickness(8, 4),
                    Foreground = XylMathNodePalette.For(XylMathNodeKind.Reference).Accent });
            if (model.References.Count == 0) _referenceRows.Children.Add(new TextBlock { Text = "暂无引用", Margin = new Thickness(8), Foreground = EditorTheme.TextSub });
            RefreshOutputs(); SetTableReadOnly(false);
        }
        finally { _syncing = false; }
        ClearResults();
    }
    private void CreateRow(bool formula, string name, string value, string unit, string description, bool? boolean)
    {
        var row = new XylEditRow(name, value, unit, description, boolean, ApplyTable, r => Run(() => RemoveRow(r, formula)), commitName: true);
        (formula ? _formulas : _inputs).Add(row); (formula ? _formulaRows : _inputRows).Children.Add(row);
        _rowNames.Add(row, name); row.EditUnitRequested += EditUnit; row.EditFormulaRequested += EditFormula;
        row.BindSelection(field => SelectRow(row, formula ? "formulas" : "inputs", field));
    }
    private void SetTableReadOnly(bool value)
    {
        _mathName.IsReadOnly = _mathDescription.IsReadOnly = value;
        foreach (var row in _inputs.Concat(_formulas)) row.SetReadOnly(value);
    }
}