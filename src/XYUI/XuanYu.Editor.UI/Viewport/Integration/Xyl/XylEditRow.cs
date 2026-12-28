using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylEditRow : Border
{
    private const string Columns = "96,112,2*,108,*,32";
    private readonly TextBox _name, _value, _unit, _description;
    private readonly ComboBox _type;
    private readonly CheckBox _booleanValue;
    private readonly Button _unitButton, _formulaButton;
    private readonly bool _output;
    private bool _changingType;
    private readonly bool _confirmFields;
    private readonly Action _changed;
    private string _committedName;
    public string Identifier => _name.Text ?? "";
    public string Expression => _value.Text ?? "";
    public string Unit => _unit.Text ?? "";
    public string Description => _description.Text ?? "";
    public bool IsBoolean => _type.SelectedIndex == 1;

    public XylEditRow(string name, string value, string unit, string description,
        bool? booleanOutput, Action changed, Action<XylEditRow> remove, bool commitName = false)
    {
        _output = booleanOutput.HasValue; _confirmFields = commitName; _changed = changed;
        var row = XylWorkspaceVisuals.TableCells(Columns);
        _committedName = name;
        _name = Field(name, commitName ? () => { } : changed); Add(row, _name, 0);
        if (commitName) WireNameCommit(changed);
        _type = EditorPropertyChoices.TypeChoice(["float64", "boolean"], (booleanOutput ?? bool.TryParse(value, out _)) ? 1 : 0, 106);
        Add(row, _type, 1); _value = Field(value, changed);
        _booleanValue = new CheckBox { IsChecked = bool.TryParse(value, out bool truth) && truth,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        _formulaButton = EditorPropertyChoices.Button("", "打开公式编辑器", () => EditFormulaRequested?.Invoke(this));
        _formulaButton.Content = EditorIconGlyphs.Create(EditorIconPaths.Formula, 16, _formulaButton.Foreground);
        EditorToolStyles.TrackGlyph(_formulaButton);
        Add(row, BuildValueCell(), 2);
        _unit = Field(unit, changed);
        _unitButton = EditorPropertyChoices.DropDownButton("选择单位", () => EditUnitRequested?.Invoke(this));
        Add(row, WithButton(_unit, _unitButton, false), 3);
        _description = Field(description, changed); Add(row, _description, 4);
        var button = XylWorkspaceVisuals.Command("删除行", EditorIconPaths.Delete, () => remove(this), local: true);
        button.Width = 28; button.Height = 28; button.MinHeight = 0; button.MinWidth = 0;
        button.Padding = new Thickness(0); Add(row, button, 5);
        Child = row; Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro); BorderBrush = EditorTheme.Border; AcceptFields();
        BorderThickness = new Thickness(0, 0, 0, 1); WireType(changed);
    }
    public event Action<XylEditRow>? EditFormulaRequested, EditUnitRequested;
    private void WireNameCommit(Action changed)
    {
        _name.LostFocus += (_, _) => { if (Identifier != _committedName) changed(); };
        _name.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { changed(); e.Handled = true; }
            else if (e.Key == Key.Escape) { _name.Text = _committedName; changed(); e.Handled = true; }
        };
    }
    public void AcceptName() { _committedName = Identifier; AcceptFields(); }
    public void SetExpression(string value) { _value.Text = value; if (_confirmFields) _changed(); }
    public void SetUnit(string value) { _unit.Text = value; if (_confirmFields) _changed(); }
    public XylModelTableRow Snapshot()
    {
        if (!_output && !IsBoolean && bool.TryParse(Expression, out _))
            throw new FormatException("请使用类型下拉框切换为 boolean。");
        return new(Identifier, Expression, Unit, _description.Text ?? "", _output && IsBoolean);
    }
    public void SetReadOnly(bool value)
    {
        _name.IsReadOnly = _value.IsReadOnly = _unit.IsReadOnly = _description.IsReadOnly = value;
        _type.IsEnabled = _booleanValue.IsEnabled = _unitButton.IsEnabled = _formulaButton.IsEnabled = !value;
    }
    private TextBox Field(string value, Action changed)
    {
        var box = new TextBox { Text = value, Height = 28, MinHeight = 0, MinWidth = 0,
            Padding = new Thickness(5, 2), VerticalContentAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(box, value);
        box.TextChanged += (_, _) => { ToolTip.SetTip(box, box.Text); if (!_changingType && !_confirmFields) changed(); };
        if (_confirmFields) WireFieldCommit(box, changed);
        return box;
    }
    private static void Add(Grid row, Control item, int column) => EditorPropertyChoices.Place(row, item, column);
    public static string FormatValue(XylValue value) => value.IsBoolean ? (value.AsBoolean() ? "true" : "false") :
        value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
}