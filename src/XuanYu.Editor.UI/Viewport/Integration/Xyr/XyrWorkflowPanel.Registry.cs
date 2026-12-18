using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private XyrWorkflowRegistry BuildProjectRegistry() =>
        _resources.CreateXyrWorkflowRegistry(Notice);

    internal void RefreshProjectRegistry() => Run(() =>
    {
        RequireDiagnosticIdle();
        FlushInline();
        var registry = BuildProjectRegistry();
        if (_documents.Any(d => !d.Draft.CanUseRegistry(registry)))
        {
            Notice("模型已删除或端口已变化；现有机制或撤销历史不兼容。保留旧编辑及试运行快照，请关闭相关机制后重新进入 XYR。保存仍按当前工程模型校验。");
            return;
        }
        _registry = registry;
        foreach (var document in _documents) document.Draft.Registry = registry;
        if (_clipboard is { } step && !XyrWorkflowDraft.SupportsSteps([step], registry))
        {
            _clipboard = null;
            Notice("模型积木定义已变化，已清除不兼容的复制内容。");
        }
        RefreshPalette(); RefreshEditor();
        Notice("已刷新工程积木目录。");
    });
}