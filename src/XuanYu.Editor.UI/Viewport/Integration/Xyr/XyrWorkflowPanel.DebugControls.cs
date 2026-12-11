using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private sealed partial class DebugPane
    {
        private void Resume(XyrWorkflowDebugCommand command)
        {
            if (!MatchesDocument) { _panel.ClearDiagnostics(); return; }
            var resume = _resume; _resume = null;
            if (resume is null) return;
            SetWaiting(false); _panel.SetDebugLocation(null);
            _heading.Text = "正在执行…（下方为上次暂停快照）";
            _panel.Notice(command == XyrWorkflowDebugCommand.Step ? "调试：单步执行。" : "调试：继续执行。");
            resume.TrySetResult(command);
        }

        private void Stop()
        {
            if (_finished) return;
            Abandon(); SetWaiting(false); _panel.SetDebugLocation(null);
            _heading.Text = "等待当前指令边界停止…";
        }

        internal void Abandon()
        {
            if (_finished) return;
            _stop.Cancel(); _resume = null;
        }
    }
}