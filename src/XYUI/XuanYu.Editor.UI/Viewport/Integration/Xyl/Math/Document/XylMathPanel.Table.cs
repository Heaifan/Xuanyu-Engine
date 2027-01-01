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
    private readonly WrapPanel _outputRows = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(EditorSpacing.Xs, 0) };
    private readonly List<XylEditRow> _inputs = [], _formulas = [];
    private readonly Dictionary<XylEditRow, string> _rowNames = [];
    private bool _formDraft;

    private Control BuildTable()
    {
        _table.MinWidth = 540;
        var info = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = EditorSpacing.Xs, Margin = new Thickness(EditorSpacing.Sm) };
        Place(info, _mathName, 0, 0); Place(info, _mathDescription, 0, 1);
        _mathName.FontSize = 13; _mathName.FontWeight = FontWeight.SemiBold;
        _mathName.PlaceholderText = "模型名称"; _mathDescription.PlaceholderText = "描述（可选）";
        _mathName.BorderBrush = _mathDescription.BorderBrush = EditorTheme.Border;
        WireModelCommit(_mathName); WireModelCommit(_mathDescription);
        BindRoot(_mathName, "name"); BindRoot(_mathDescription, "description");
        info.IsVisible = false;
        Button infoToggle = null!;
        infoToggle = GraphButton("展开", () =>
        {
            info.IsVisible = !info.IsVisible;
            infoToggle.Content = info.IsVisible ? "收起" : "展开";
        });
        _table.Children.Add(XylWorkspaceVisuals.Pane("模型信息", "Types/code", info, XylExperimentPalette.Model, infoToggle));
        _table.Children.Add(BuildTableSections());
        return new ScrollViewer { Content = _table, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
    }
    private Control RowSection(string title, StackPanel rows, bool formula, Action add)
    {
        var colors = XylWorkspaceVisuals.Math(formula ? XylMathNodeKind.Formula : XylMathNodeKind.Input);
        var button = GraphButton(formula ? "添加公式" : "添加参数", formula ? EditorIconPaths.Formula : EditorIconPaths.AddInput, add);
        button.Foreground = EditorTheme.TextMain; button.BorderBrush = EditorTheme.Border;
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
                _referenceRows.Children.Add(ReferenceRow(alias, id));
            if (model.References.Count == 0) _referenceRows.Children.Add(new TextBlock { Text = "暂无引用", Margin = new Thickness(EditorSpacing.Md), Foreground = EditorTheme.TextSub });
            RefreshReferenceHeading(); RefreshOutputs(); SetTableReadOnly(false);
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
        _mathName.IsReadOnly = value || _session.AssetId.HasValue; _mathDescription.IsReadOnly = value;
        foreach (var row in _inputs.Concat(_formulas)) row.SetReadOnly(value);
    }
}