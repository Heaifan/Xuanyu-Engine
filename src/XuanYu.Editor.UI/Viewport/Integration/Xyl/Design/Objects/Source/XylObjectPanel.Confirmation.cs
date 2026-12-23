using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private void ConfirmObjectDefinition(string text)
    {
        var current = XylExperimentJson.ApplyObjectSource(_objects.Source, new XylExperimentObjects());
        var candidate = XylExperimentJson.ApplyObjectSource(text, current);
        foreach (var item in _objects.Objects)
        {
            var next = candidate.Objects.FirstOrDefault(o => o.Id == item.Id);
            if (_assets?.IsLinked(item.Id) == true && next is null)
                throw new InvalidOperationException("请通过资源菜单移出对象，JSON 不可移除已登记资产。");
            if (item.XysTemplateId.HasValue && (next is null ||
                XylExperimentJson.SerializeObject(item) != XylExperimentJson.SerializeObject(next)))
                throw new InvalidOperationException("XYS 绑定对象只读，请在 XYS 修改。");
        }
        foreach (var item in candidate.Objects.Where(o => o.XysTemplateId.HasValue))
            if (!_objects.Objects.Any(o => o.Id == item.Id && o.XysTemplateId == item.XysTemplateId))
                throw new InvalidOperationException("请通过绑定入口选择 XYS 实体模板。");
        _objects.ApplySource(XylExperimentJson.SerializeObjects(candidate));
    }

    private void SaveConfirmedObjects()
    {
        if (_experimentCopy || _assets is not { } assets) return;
        foreach (var item in _objects.Objects.ToArray())
        {
            if (assets.IsSaved(item)) continue;
            string path = assets.Save(item.Id);
            _assetCommands?.RefreshToolTree(path);
        }
    }
}