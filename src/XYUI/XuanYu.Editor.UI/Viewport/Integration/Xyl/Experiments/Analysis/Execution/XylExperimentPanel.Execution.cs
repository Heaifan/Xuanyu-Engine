using Avalonia.Threading;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private async void Start()
    {
        if (_localModelEditor is not null || _localObjectEditor is not null) { _status("请先应用或放弃实验副本。"); return; }
        if (_running is not null) { _status("实验正在运行。"); return; }
        XylExperimentPlan plan;
        try { ApplySettings(); plan = _session.Plan(); }
        catch (Exception e) { _status(e.Message); _summary.Text = e.Message; return; }
        var state = _session.State;
        using var cancellation = new CancellationTokenSource(); _running = cancellation;
        _progress.Maximum = plan.PlannedRuns; _progress.Value = 0;
        _progressText.Text = $"运行中 · 0 / {plan.PlannedRuns}";
        try
        {
            var result = await Task.Run(() => XylExperimentRunner.Run(plan, cancellation.Token, p =>
            {
                if (p.Completed != p.Total && p.Completed % 256 != 0) return;
                Dispatcher.UIThread.Post(() =>
                {
                    if (!ReferenceEquals(_running, cancellation)) return;
                    _progress.Value = p.Completed; _progressText.Text = $"运行中 · {p.Completed} / {p.Total}";
                });
            }));
            if (!ReferenceEquals(_running, cancellation)) return;
            _history.Append(state, result, DateTimeOffset.UtcNow);
            _session.AcceptResult(state, result); _page = 0;
            _progress.Value = result.Samples.Count;
            _progressText.Text = $"{(result.Cancelled ? "已取消" : "已完成")} · {result.Samples.Count} / {result.PlannedRuns}";
            _status("实验：" + _progressText.Text); RenderResults();
            SetOperationNotice($"已添加实验记录 · {_history.Records.Count} 条");
            if (!result.Cancelled) SetWorkspaceMode(WorkspaceMode.Results);
        }
        catch (Exception e)
        { if (ReferenceEquals(_running, cancellation)) { _status("实验失败：" + e.Message); _progressText.Text = e.Message; } }
        finally { if (ReferenceEquals(_running, cancellation)) { _running = null; AutoSaveExperiment(); } }
    }
}