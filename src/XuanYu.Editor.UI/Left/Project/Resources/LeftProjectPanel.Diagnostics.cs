using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private bool _changingExpansion;

    private void SetBranchExpansion(TreeViewItem item, bool expanded)
    {
        // 修改后代的 IsExpanded 也会同步触发属性变更；整棵子树只遍历一次。
        if (_changingExpansion) return;
        if (_scope == ProjectResourceScope.Workflow)
        {
            item.IsExpanded = expanded;
            return;
        }
        _changingExpansion = true;
        try { ApplyBranchExpansion(item, expanded); }
        finally { _changingExpansion = false; }
    }

    private static void ApplyBranchExpansion(TreeViewItem item, bool expanded)
    {
        if (item.Items.Count == 0) return;
        item.IsExpanded = expanded;
        foreach (var child in item.Items.OfType<TreeViewItem>())
            ApplyBranchExpansion(child, expanded);
    }

    private void LogReferenceReport(ProjectReferenceReport report)
    {
        foreach (var issue in report.Issues)
            _wb.Log.Write($"[XYA/引用] {issue.Path}：{issue.Message}");
    }
}