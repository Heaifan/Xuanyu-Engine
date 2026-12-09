using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Guid? _experimentAssetId;
    private XylExperimentSessionState? _savedExperimentState;
    private XylExperimentLayout? _savedExperimentLayout;
    private XuanYu.Core.Xyl.XylExperimentResult? _savedExperimentResult;
    private long _savedHistoryRevision;

    internal bool HasPendingEdits => _running is not null || _localModelEditor is not null ||
        _localObjectEditor is not null || !ReferenceEquals(_savedExperimentState, _session.State) ||
        !ReferenceEquals(_savedExperimentResult, _session.Result) || _savedHistoryRevision != _history.Revision || SettingsChanged() ||
        (_experimentAssetId.HasValue && !SameLayout(_savedExperimentLayout, CaptureExperimentLayout()));

    private bool SettingsChanged() => _seed.Text != _session.State.Seed.ToString() ||
        _repeats.Text != _session.State.Repetitions.ToString() || _budget.Text != _session.State.MaxRuns.ToString();

    private static bool SameLayout(XylExperimentLayout? a, XylExperimentLayout b) => a is not null &&
        a.Nodes == b.Nodes && a.Mode == b.Mode && Math.Abs(a.TableRatio - b.TableRatio) < .01 && Math.Abs(a.GraphRatio - b.GraphRatio) < .01 &&
        a.Positions.SequenceEqual(b.Positions);

    private void MarkExperimentSaved(Guid? id)
    {
        _experimentAssetId = id;
        _savedExperimentState = _session.State;
        _savedExperimentResult = _session.Result;
        _savedHistoryRevision = _history.Revision;
        _savedExperimentLayout = CaptureExperimentLayout(captureRatio: false);
    }

    private void RequireExperimentIdle()
    {
        if (_running is not null || _localModelEditor is not null || _localObjectEditor is not null)
            throw new InvalidOperationException("请先结束实验运行或应用/放弃副本编辑。");
    }

    private void ConfirmExperimentSwitch(Action action)
    {
        RequireExperimentIdle();
        if (!HasPendingEdits) { action(); return; }
        var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
        commands.ShowPrompt("切换实验", "当前实验存在未保存修改，是否放弃并切换？", null, "放弃并切换", () => Run(action), this);
    }

    private void NewExperiment() => ConfirmExperimentSwitch(() =>
    {
        _session.Reset(); ResetExperimentPresentation(); Refresh(); MarkExperimentSaved(null);
        SetOperationNotice("新建实验 · 尚未保存", neutral: true);
    });

    internal void OpenExperiment(string path, Action opened) => Run(() =>
    {
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        if (_experimentAssetId is Guid id && resources.ReadIdentity(path) == id) { opened(); return; }
        ConfirmExperimentSwitch(() =>
        {
            var (assetId, asset) = resources.OpenXylExperiment(path);
            LoadExperimentAsset(assetId, asset, path); opened();
        });
    });

    internal void SaveExperiment(bool copy = false) => Run(() =>
    {
        RequireExperimentIdle();
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        ApplySettings();
        if (!copy && _experimentAssetId is Guid id)
        {
            FinishExperimentSave(resources.UpdateXylExperiment(id, SnapshotExperiment()));
            return;
        }
        var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
        string name = _experimentAssetId is Guid current && resources.InspectReferences().Find(current) is string path
            ? Path.GetFileNameWithoutExtension(path) + "_副本" : "新实验";
        var field = new TextBox { Text = name };
        commands.ShowPrompt(copy ? "另存为实验工程" : "保存实验工程", "保存配置、布局与运行结果至 Simulation/Experiments 下的独立工程。", field,
            "保存", () =>
            {
                RequireExperimentIdle(); ApplySettings();
                FinishExperimentSave(resources.CreateXylExperiment(field.Text ?? "", SnapshotExperiment()));
            }, this);
    });

    private XylExperimentAsset SnapshotExperiment() => _history.Capture(_session, CaptureExperimentLayout());

    private void LoadExperimentAsset(Guid id, XylExperimentAsset asset, string path)
    {
        _session.RestoreConfiguration(asset.Configuration);
        ResetExperimentPresentation();
        _history.Restore(asset);
        if (asset.Result is { } result)
            _session.AcceptResult(asset.ResultConfiguration ?? _session.State, result);
        ApplyExperimentLayout(asset.Layout); Refresh();
        MarkExperimentSaved(id); _commands?.LocateToolResource(path);
        SetOperationNotice("已打开实验：" + Path.GetFileNameWithoutExtension(path));
    }

    private void FinishExperimentSave(string path)
    {
        MarkExperimentSaved(_resources!.ReadIdentity(path)!.Value);
        _commands?.RefreshToolTree(path); _commands?.LocateToolResource(path);
        SetOperationNotice("已保存实验工程：" + Path.GetFileNameWithoutExtension(path) +
            (_session.Result is { } result ? $" · {result.Samples.Count} 个样本" : " · 尚未运行"));
    }

    private void ResetExperimentPresentation()
    {
        _history.Clear();
        _page = 0; _progress.Value = 0; _progressText.Text = "尚未运行";
        _collapsedMaterials.Clear(); _inputExpanded.Clear(); _inputObjects.Clear();
        _advancedSettings.IsVisible = false; ResetNodes();
    }
}