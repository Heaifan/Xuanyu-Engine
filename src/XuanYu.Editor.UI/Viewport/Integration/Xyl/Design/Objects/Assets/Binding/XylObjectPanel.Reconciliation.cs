namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    internal void RefreshBoundSources() { if (_assets is not null) ReconcileAssetFiles(); }
    private void ReconcileAssetFiles() => Run(() =>
    {
        var previous = _objects.Objects.Select(o => o.Id).ToHashSet();
        if (_fieldPending?.Invoke() == true || _descriptionPending?.Invoke() == true) return;
        if (_assets?.Reconcile() != true) return;
        RefreshObjectSourceRows(previous);
        if (_sourceDraft)
        {
            _sourceTimer.Stop(); _sourceExternalChange = true;
            SourceFeedback("资产已改名或删除；源码草稿已保留，请更新或放弃后继续。", true);
        }
        else SyncObjectSource();
        PersistWorkspace();
    });
}