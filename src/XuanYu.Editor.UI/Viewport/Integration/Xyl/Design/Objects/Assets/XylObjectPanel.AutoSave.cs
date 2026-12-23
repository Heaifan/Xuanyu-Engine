namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private void SaveEditedObject(Guid id, bool refreshTree = false)
    {
        if (_experimentCopy || _assets is not { } assets || !assets.IsLinked(id)) return;
        if (assets.IsSaved(_objects.Get(id))) return;
        string path = assets.Save(id);
        if (refreshTree) _assetCommands?.RefreshToolTree(path);
    }
}