using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly StackPanel _mathInspector = EditorInspectorStyles.CreateBody();
    private Func<bool>? _inspectorPending;
    private Action? _commitInspector;
    private Control BuildMathInspector() => XylWorkspaceVisuals.Pane("模型检查器", "Types/code",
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
        _mathInspector.Children.Add(new TextBlock { Text = row.Identifier, FontWeight = FontWeight.SemiBold,
            FontSize = 16, Margin = new Thickness(8), Foreground = XylExperimentPalette.Model.Accent });
        _mathInspector.Children.Add(new TextBlock { Text = input ? "输入参数" : "自由公式 / 模型调用",
            Margin = new Thickness(8, 0), Foreground = EditorTheme.TextSub });
        _mathInspector.Children.Add(new TextBlock { Text = row.IsBoolean ? "boolean" : "float64", Margin = new Thickness(8, 0) });
        var value = new TextBox { Text = row.Expression, AcceptsReturn = !input, TextWrapping = TextWrapping.Wrap };
        var unit = new TextBox { Text = row.Unit };
        var description = new TextBox { Text = row.Description, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
        void Commit()
        {
            if ((_source.Text ?? "") != _snapshot || _invalid || _formDraft)
                throw new InvalidOperationException("请先确认模型草稿。");
            row.EditInspector(value.Text ?? "", unit.Text ?? "", description.Text ?? "");
        }
        foreach (var field in new[] { value, unit, description })
            field.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter || (field.AcceptsReturn && !e.KeyModifiers.HasFlag(KeyModifiers.Control))) return;
                Run(Commit); e.Handled = true;
            };
        _commitInspector = Commit;
        _inspectorPending = () => value.Text != row.Expression || unit.Text != row.Unit || description.Text != row.Description;
        var fields = new StackPanel { Margin = new Thickness(EditorSpacing.InspectorPadding), Spacing = EditorSpacing.InspectorRowGap, Children =
        {
            new TextBlock { Text = input ? "默认值" : "表达式" },
            input && !row.IsBoolean ? EditorNumericSteps.Typed(value, "Float64", row.Unit, null) : value,
            new TextBlock { Text = "单位" }, unit, new TextBlock { Text = "说明" }, description,
            GraphButton("确认修改", Commit)
        }};
        if (!input) fields.Children.Add(GraphButton("公式编辑器", () => EditFormula(row)));
        fields.Children.Add(GraphButton("单位选择", () => EditUnit(row)));
        var group = new XuanYu.Editor.UI.Right.RightPropertyGroup("参数与说明");
        group.AddControl(fields);
        _mathInspector.Children.Add(group);
    }
}