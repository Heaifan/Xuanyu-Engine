using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private void OpenFormula(Guid id, string source, bool condition, Action<string> apply) => Run(() =>
    {
        var editor = new EditorFormulaEditor(source, new Dictionary<string, XylValue>(),
            condition ? true : (bool?)null, variableNames: _draft.AvailableVariables(id), deferMissingValues: true);
        _assets.ShowPrompt("XYL 公式编辑器 · XYR", "工作流变量的值由运行时决定；此处不使用虚构数值试算。",
            editor, "确定", () => apply(editor.Accept()), this, 740);
    });
}