using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private readonly bool _experimentCopy;
    private Action<string>? _applyObjectCopy;
    internal void OpenExperimentCopy(XylExperimentObject item, Action<string> apply)
    {
        _applyObjectCopy = apply;
        _objects.AddDefinition(item); _objects.ClearHistory();
        _expanded.Add(item.Id); _selected = item.Id; _property = null;
        RenderRows(); Inspect(); SyncObjectSource();
    }
    internal void ApplyExperimentCopy()
    {
        ApplyObjectSource(); RequireObjectClean();
        _commitField?.Invoke(); _commitDescription?.Invoke();
        (_applyObjectCopy ?? throw new InvalidOperationException("没有实验对象副本。"))(_objects.Source);
    }
    private void RemoveSelectedForMode()
    {
        if (_experimentCopy && _property is null)
            throw new InvalidOperationException("移出实验对象请返回实验工作区操作。");
        RemoveSelected();
    }
    internal void StopExperimentCopy()
    {
        _sourceTimer.Stop(); _applyObjectCopy = null;
        BeforeViewChanged = null; ViewChanged = null;
    }
}