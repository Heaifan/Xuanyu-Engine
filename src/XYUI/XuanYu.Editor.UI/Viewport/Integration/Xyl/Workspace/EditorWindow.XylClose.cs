using Avalonia.Controls;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private bool _discardXyl, _exitXylApproved;
    private void LeaveXylView()
    {
        if (_simulationLabHost.IsVisible && _simulationLabHost.Content is XylPanel panel) panel.SaveWorkspaceState();
        ReleaseSimulationLabDock();
    }
    private bool HasXylPendingEdits() => _simulationLabHost.Content is XylPanel panel && panel.HasPendingObjectEdits;
    private bool HasProfessionalPendingEdits() => HasXylPendingEdits() || HasWorkflowPendingEdits() || HasXysIndependentPendingEdits();
    private void CloseWithXylDiscard(Action close)
    {
        _discardXyl = true;
        try { close(); } finally { _discardXyl = false; }
    }
    private void PrepareXylProjectClose()
    {
        if (!_discardXyl && HasProfessionalPendingEdits())
            throw new InvalidOperationException("XYS、XYL 或 XYR 存在未保存修改，请先保存，或从项目菜单确认放弃并关闭。");
        if (_simulationLabHost.Content is XylPanel panel) panel.SaveWorkspaceState(required: true);
    }
    private void GuardXylWindowClose(object? sender, WindowClosingEventArgs e)
    {
        if (_exitXylApproved) return;
        var panel = _simulationLabHost.Content as XylPanel;
        if (!HasProfessionalPendingEdits())
        {
            try { panel?.SaveWorkspaceState(required: true); }
            catch (Exception error)
            {
                e.Cancel = true;
                _leftPanel.ProjectPanel.ShowPrompt("退出失败", error.Message, null, "确定", () => { }, this);
            }
            return;
        }
        e.Cancel = true;
        _leftPanel.ProjectPanel.ShowPrompt("退出编辑器", "XYS、XYL 或 XYR 有未保存修改。取消后可返回保存。",
            null, "放弃并退出", () =>
            {
                panel?.SaveWorkspaceState(required: true); _exitXylApproved = true;
                Dispatcher.UIThread.Post(Close);
            }, this, dangerous: true);
    }
}