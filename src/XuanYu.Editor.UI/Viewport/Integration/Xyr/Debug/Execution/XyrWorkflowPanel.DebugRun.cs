using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private sealed partial class DebugPane
    {
        private XyrWorkflowDebugCommand Pause(XyrWorkflowTrace trace, XyrWorkflowTraceEntry entry)
        {
            var resume = new TaskCompletionSource<XyrWorkflowDebugCommand>(TaskCreationOptions.RunContinuationsAsynchronously);
            var records = trace.Snapshot();
            Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (!_panel.IsCurrentDiagnostic(this) || _stop.IsCancellationRequested) return;
                _resume = resume;
                _pausedItem = Populate(records, entry.Sequence);
                _heading.Text = $"已暂停 · Tick {entry.Tick} · {entry.DisplayName}（执行前）";
                _panel.SetDebugLocation(entry.StepId); LocateSelected();
                _panel.Notice($"调试暂停：{entry.DisplayName}（执行前）{(_breakpoints.Contains(entry.StepId) ? " · 命中断点" : "")}。");
                SetWaiting(true);
            }).GetAwaiter().GetResult();
            // 等待仅发生于隔离运行线程，保留真实同步调用栈。
            return resume.Task.WaitAsync(_stop.Token).GetAwaiter().GetResult();
        }

        internal async Task RunAsync()
        {
            var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger(_breakpoints, Pause, _stop.Token));
            string summary;
            _panel.Notice("开始调试：隔离世界（字段指令使用当前项目场景快照），固定种子 42，首条指令前暂停。");
            try
            {
                var run = XyrWorkflowPreview.Prepare(_snapshot, _panel._registry, trace, null,
                    label => Dispatcher.UIThread.Post(() =>
                    {
                        if (_panel.IsCurrentDiagnostic(this)) _panel.Notice(label);
                    }), _panel._world());
                var execution = await Task.Run(run);
                if (_panel.IsCurrentDiagnostic(this))
                    foreach (var pair in execution.Result.Outputs)
                        _panel.Notice($"输出：{pair.Key} = {TraceValue(pair.Value)}");
                summary = $"调试完成：Tick {execution.Tick}，{execution.Result.Outputs.Count} 项输出。";
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            { summary = "调试已停止；隔离世界已释放。"; }
            catch (Exception error) { summary = "调试异常：" + error.Message; }
            _finished = true; _resume = null; _stop.Dispose();
            if (!_panel.IsCurrentDiagnostic(this)) return;
            Complete(trace, summary + " 未修改项目世界；调试耗时不作为性能基准。");
            _panel.Notice(summary);
            _panel.Notice($"调试记录：{trace.Entries.Count} 条（含未执行的停止位置）。");
        }

        internal void ShowTrace(XyrWorkflowTrace trace, string summary)
        {
            _finished = true; _stop.Dispose();
            Complete(trace, summary);
        }

        private void Complete(XyrWorkflowTrace trace, string summary)
        {
            SetWaiting(false); _panel.SetDebugLocation(null); _heading.Text = summary;
            int selected = trace.Entries.LastOrDefault(e => e.Error is not null)?.Sequence ?? trace.Entries.LastOrDefault()?.Sequence ?? 0;
            Populate(trace.Snapshot(), selected);
            if (trace.Entries.Count == 0)
            { _details.Children.Clear(); _details.Children.Add(EditorInspectorStyles.Empty("没有执行记录")); }
        }

        private TreeViewItem? Populate(IReadOnlyList<XyrWorkflowTraceEntry> records, int selected)
        {
            _populating = true;
            try { return PopulateTraceTree(_tree, records, selected, _debugging ? _breakpoints : null); }
            finally { _populating = false; }
        }
    }
}