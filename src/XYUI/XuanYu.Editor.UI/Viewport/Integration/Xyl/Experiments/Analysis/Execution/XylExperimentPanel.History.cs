using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly XylExperimentHistory _history = new();

    private Button HistoryButton() => AnalysisButton($"历史记录 ({_history.Records.Count})", false,
        () => Run(OpenHistory));

    private void OpenHistory()
    {
        RequireExperimentIdle();
        var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
        var list = new StackPanel { Spacing = EditorSpacing.Sm, Width = 480 };
        var footer = ButtonFor("关闭", () => { });
        var dialog = new CenteredEditorDialog { Title = "实验历史记录", Content = list, Footer = footer };
        footer.Click += (_, _) => dialog.Hide();
        void Rebuild()
        {
            list.Children.Clear();
            list.Children.Add(Label("查看旧结果不会修改当前实验配置。记录变更自动保存。"));
            if (_history.Records.Count == 0) list.Children.Add(Label("尚无运行记录。"));
            foreach (var record in _history.Records.Reverse())
            {
                var info = record.Info; var result = record.Result;
                bool active = info.Id == _history.Active?.Info.Id;
                var name = new TextBox { Text = info.Name, MinWidth = 180 };
                var actions = new WrapPanel { Orientation = Orientation.Horizontal };
                actions.Children.Add(AnalysisButton(active ? "正在查看" : "查看", active, () => Run(() =>
                { _history.Select(info.Id); ApplyHistorySelection(); dialog.Hide(); })));
                actions.Children.Add(AnalysisButton("重命名", false, () => Run(() =>
                { _history.Rename(info.Id, name.Text ?? ""); NotifyHistoryChanged(); Rebuild(); })));
                actions.Children.Add(AnalysisButton(info.Pinned ? "取消保留" : "保留", info.Pinned, () => Run(() =>
                { _history.SetPinned(info.Id, !info.Pinned); NotifyHistoryChanged(); Rebuild(); })));
                if (!info.Pinned)
                {
                    var delete = AnalysisButton("删除", false, () =>
                    commands.ShowPrompt("删除实验记录", $"永久删除记录：{info.Name}？确认后自动保存。", null,
                        "删除", () => { bool wasActive = _history.Active?.Info.Id == info.Id;
                            _history.Remove(info.Id); if (wasActive) ApplyHistorySelection(); else NotifyHistoryChanged(); Rebuild(); }, list, dangerous: true));
                    EditorDangerButtonStyle.Apply(delete);
                    actions.Children.Add(delete);
                }
                string time = info.CreatedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "时间未知（旧版结果）";
                string summary = $"{time} · {(result.Cancelled ? "已取消" : "完成")} {result.Samples.Count}/{result.PlannedRuns} · 失败 {result.Samples.Count(s => !s.Succeeded)} · 种子 {result.Seed}";
                list.Children.Add(new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
                    Padding = new Thickness(EditorSpacing.Md), Child = new StackPanel { Spacing = EditorSpacing.Sm,
                        Children = { name, Label(summary), actions } } });
            }
        }
        Rebuild(); dialog.ShowAt(this);
    }

    private void ApplyHistorySelection()
    {
        if (_history.Active is { } record)
        {
            var state = record.Configuration;
            if (ReferenceEquals(state, _session.State) || XylExperimentConfigurationJson.Serialize(state) ==
                XylExperimentConfigurationJson.Serialize(_session.State)) state = _session.State;
            _session.AcceptResult(state, record.Result);
        }
        else _session.ClearResult();
        _page = 0; UpdateWorkspaceProgress(); NotifyHistoryChanged();
    }

    private void NotifyHistoryChanged()
    {
        RenderResults();
        SetOperationNotice($"实验记录 · {_history.Records.Count} 条"); AutoSaveExperiment();
    }
}