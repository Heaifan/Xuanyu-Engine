namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void LocateGraphicResource(string path)
    {
        if (_graphicsTree is { } tree) tree.LocateToolResource(path);
        else if (_dockedAssetPanel is { } assets) assets.LocateAssetInTree(path);
        else throw new InvalidOperationException("图形资源树尚未接入。");
    }

    internal void OpenProjectToolResource(string path)
    {
        Run(() =>
        {
            var resources = _projectResources ?? throw new InvalidOperationException("请先打开项目。");
            PrepareSourceEdit();
            if (resources.Graphics.Contains(path) && Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase))
            {
                if (_animationMode) SetMode(false);
                ShowVectorWorkspace(); OpenLibraryAsset(path);
                _graphicsTree?.RefreshToolTree(path);
                return;
            }
            if (!resources.EntityPackageFiles().Contains(path)) throw new InvalidOperationException("不是项目内的专业工具资源。");
            ShowEntityWorkspace(); _entityWorkspace!.OpenProjectPackageFromTree(path);
        });
    }
}