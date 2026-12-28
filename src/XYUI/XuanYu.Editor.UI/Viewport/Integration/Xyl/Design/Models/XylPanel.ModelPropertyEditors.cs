using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private readonly EditorFormulaEditorWindow _formulaEditorWindow = new();
    private void EditModelFormula(XylEditRow row) => Run(() =>
    {
        RequireValidSource();
        SelectModelItem(new("outputs", row.Identifier, "expression"), row);
        var parameters = _parameterRows.Select(r => r.Snapshot()).ToArray();
        var values = parameters.ToDictionary(p => p.Name, p => p.ToParameter().DefaultValue, StringComparer.Ordinal);
        var editor = new EditorFormulaEditor(row.Expression, values, row.IsBoolean);
        _formulaEditorWindow.ShowFormulaAt(this, "公式编辑器 · " + row.Identifier, editor, row.SetExpression);
    });
    private void EditModelUnit(XylEditRow row) => Run(() =>
    {
        RequireValidSource();
        SelectModelItem(new(_parameterRows.Contains(row) ? "parameters" : "outputs", row.Identifier, "unit"), row);
        var editor = new EditorUnitPicker(row.Unit);
        ShowModelEditor("单位选择", editor, () => row.SetUnit(editor.Value));
    });
    private void ShowModelEditor(string title, Control content, Action commit)
    {
        var error = new TextBlock { Foreground = EditorTheme.Error, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Children = { content, error } };
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        var dialog = new CenteredEditorDialog { Title = title, Content = body, Footer = footer };
        footer.Children.Add(EditorPropertyChoices.Button("取消", "保留原值", dialog.Hide));
        void Confirm()
        {
            try { commit(); dialog.Hide(); } catch (Exception exception) { error.Text = exception.Message; }
        }
        footer.Children.Add(EditorPropertyChoices.Button("确定", "应用修改", Confirm));
        if (content is EditorUnitPicker units) units.ConfirmRequested += Confirm;
        dialog.ShowAt(this);
    }
}