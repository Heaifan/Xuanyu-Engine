using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly StackPanel _mathInspector = EditorInspectorStyles.CreateBody();
    private Func<bool>? _inspectorPending;
    private Action? _commitInspector;
    private Control BuildMathInspector() => XylWorkspaceVisuals.Pane("属性检查器", "Types/data",
        EditorInspectorStyles.Scroll(_mathInspector), XylExperimentPalette.Model);

    private void UpdateMathInspector()
    {
        _mathInspector.Children.Clear(); _inspectorPending = null; _commitInspector = null;
        if (_selectedRow is not { } row)
        {
            _mathInspector.Children.Add(EditorInspectorStyles.Empty("选择输入、公式或节点查看详细信息"));
            return;
        }
        bool input = _inputs.Contains(row);
        _mathInspector.Children.Add(new RightObjectHeader(row.Identifier,
            (input ? "输入参数" : "自由公式 / 模型调用") + " · " + (row.IsBoolean ? "boolean" : "float64"),
            nameColor: XylExperimentPalette.Model.Accent));
        var value = new TextBox { Text = row.Expression, AcceptsReturn = !input, TextWrapping = TextWrapping.Wrap };
        var boolean = new CheckBox { IsChecked = bool.TryParse(row.Expression, out bool selected) && selected };
        string ReadValue() => input && row.IsBoolean ? (boolean.IsChecked == true ? "true" : "false") : value.Text ?? "";
        var unit = new TextBox { Text = row.Unit };
        var description = new TextBox { Text = row.Description, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
        void Commit()
        {
            if ((_source.Text ?? "") != _snapshot || _invalid || _formDraft)
                throw new InvalidOperationException("请先确认模型草稿。");
            row.EditInspector(ReadValue(), unit.Text ?? "", description.Text ?? "");
        }
        foreach (var field in new[] { value, unit, description })
            field.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter || (field.AcceptsReturn && !e.KeyModifiers.HasFlag(KeyModifiers.Control))) return;
                Run(Commit); e.Handled = true;
            };
        _commitInspector = Commit;
        _inspectorPending = () => ReadValue() != row.Expression || unit.Text != row.Unit || description.Text != row.Description;
        Control valueField = input
            ? row.IsBoolean ? boolean : EditorNumericSteps.Typed(value, "Float64", row.Unit, null)
            : value;
        var valueRow = EditorInspectorRows.Create(input ? "默认值" : "表达式", labelWidth: 48);
        EditorPropertyChoices.Place(valueRow, valueField, 1);
        var unitRow = EditorInspectorRows.Create("单位", labelWidth: 48);
        EditorPropertyChoices.Place(unitRow, unit, 1);
        var descriptionRow = EditorInspectorRows.Create("说明", labelWidth: 48);
        EditorPropertyChoices.Place(descriptionRow, description, 1);
        var fields = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Children =
        {
            valueRow, unitRow, descriptionRow, GraphButton("确认修改", Commit)
        }};
        if (!input) fields.Children.Add(GraphButton("公式编辑器", () => EditFormula(row)));
        fields.Children.Add(GraphButton("单位选择", () => EditUnit(row)));
        var group = XylWorkspaceVisuals.InspectorGroup("参数与说明", fields);
        _mathInspector.Children.Add(group);
    }
}