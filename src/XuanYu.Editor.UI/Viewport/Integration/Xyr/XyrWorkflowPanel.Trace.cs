using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private DebugPane? _diagnostics;

    private bool IsCurrentDiagnostic(DebugPane pane) => ReferenceEquals(_diagnostics, pane);

    private void RequireDiagnosticIdle()
    {
        if (_diagnostics?.IsRunning == true)
            throw new InvalidOperationException("请先停止或完成当前调试，再启动新的运行。");
    }

    private DebugPane OpenDiagnostics(bool debugging)
    {
        ClearDiagnostics();
        var pane = new DebugPane(this, _active, debugging);
        _diagnostics = pane;
        _bottom.ShowMechanismDiagnostics(pane, pane.Commands);
        return pane;
    }

    internal void ClearDiagnostics()
    {
        if (_diagnostics is { } pane)
        {
            _diagnostics = null;
            if (pane.IsRunning) _log("[XYR/工作流] 调试会话已释放，请求在指令边界停止。");
            pane.Abandon();
            SetDebugLocation(null);
        }
        _bottom.SetMechanismContent(null);
    }
}