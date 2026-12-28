using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly EditorFormulaEditorWindow _formulaEditorWindow = new();
    private void EditUnit(XylEditRow row) => Run(() =>
    {
        RequireSource(); var model = _session.Definition;
        var units = model.Inputs.Select(p => p.Unit).Concat(model.Formulas.Select(f => f.Unit));
        var editor = new EditorUnitPicker(row.Unit, units);
        _dialog("单位选择", editor, () => row.SetUnit(editor.Value));
    });
    private void EditFormula(XylEditRow row) => EditFormula(row, "公式编辑器 · " + row.Identifier, row.SetExpression);
    private void EditFormula(XylEditRow row, string title, Action<string> commit) => Run(() =>
    {
        RequireSource(); var model = _session.Definition;
        var symbols = _session.FormulaVariables(ResourcesOfModel, row.Identifier);
        var values = symbols.Where(p => p.Value.HasValue).ToDictionary(p => p.Key, p => p.Value!.Value, StringComparer.Ordinal);
        var editor = new EditorFormulaEditor(row.Expression, values, row.IsBoolean,
            source => PreviewFormula(row.Identifier, source), model.References.Keys.ToHashSet(StringComparer.Ordinal),
            symbols.Keys.ToArray());
        _formulaEditorWindow.ShowFormulaAt(this, title, editor, commit);
    });
    private XylValue PreviewFormula(string name, string expression)
    {
        var model = _session.Definition;
        var candidate = model with
        {
            Formulas = model.Formulas.Select(f => f.Name == name ? f with { Expression = expression } : f).ToArray(),
            Outputs = [name]
        };
        return ResourcesOfModel.CompileXylMathModel(candidate, _session.AssetId).Evaluate()[name];
    }
}