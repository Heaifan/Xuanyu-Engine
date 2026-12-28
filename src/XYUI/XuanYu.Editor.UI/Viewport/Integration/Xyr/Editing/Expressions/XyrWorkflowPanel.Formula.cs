using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly EditorFormulaEditorWindow _formulaEditorWindow = new();
    private void OpenFormula(Guid id, string source, bool? expected, Action<string> apply) => Run(() =>
    {
        var editor = new EditorFormulaEditor(source, new Dictionary<string, XylValue>(),
            expected, variableNames: _draft.AvailableVariables(id), deferMissingValues: true);
        _formulaEditorWindow.ShowFormulaAt(this, "XYL 公式编辑器 · XYR", editor, expression =>
        {
            if (_assets.IsSimulating) throw new InvalidOperationException("请先停止模拟。");
            apply(expression);
        }, "工作流变量的值由运行时决定；此处不使用虚构数值试算。");
    });
}