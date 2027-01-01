namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void AutoSaveExperiment()
    {
        if (_resources is null || _running is not null || _localModelEditor is not null || _localObjectEditor is not null || _sourceInvalid || _sourceTimer.IsEnabled) return;
        if (_experimentAssetId is not Guid id)
        { SetOperationNotice("配置已更新 · 尚未关联实验资产，请保存"); return; }
        if (!HasPendingEdits) return;
        try
        {
            string path = _resources.UpdateXylExperiment(id, SnapshotExperiment());
            MarkExperimentSaved(id);
            SetOperationNotice("已保存实验 · " + Path.GetFileNameWithoutExtension(path) + (SettingsChanged() ? " · 设置草稿未确认" : ""));
        }
        catch (Exception error)
        {
            SetOperationNotice("自动保存失败：" + error.Message, error: true);
            _status("实验自动保存失败：" + error.Message);
        }
    }

    internal void ExperimentHistory(bool redo) => Run(() => Edit(() => _session.History(redo)));
}