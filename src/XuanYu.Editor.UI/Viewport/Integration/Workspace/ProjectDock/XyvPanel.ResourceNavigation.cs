namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void LocateGraphicResource(string path)
    {
        if (_graphicsTree is { } tree)
        {
            _graphicsDock?.ShowGraphicThumbnails(false);
            if (!tree.GraphicPathVisible(path)) _libraryMotionChoice.SelectedIndex = 2;
            tree.LocateToolResource(path);
        }
        else if (_dockedAssetPanel is { } assets) assets.LocateAssetInTree(path);
        else throw new InvalidOperationException("图形资源树尚未接入。");
    }
    private void SelectGraphicTile(string path)
    {
        if (_graphicsDock is { ShowingThumbnails: true } && _graphicsTree is { } tree) tree.SelectGraphicThumbnail(path);
        else LocateGraphicResource(path);
    }
    private void RevealGraphicAsset(string path)
    {
        if (_graphicsTree is not { } tree) return;
        if (!tree.GraphicPathVisible(path)) _libraryMotionChoice.SelectedIndex = 2;
        tree.RefreshToolTree(path);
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
                RevealGraphicAsset(path);
                return;
            }
            if (!resources.EntityPackageFiles().Contains(path)) throw new InvalidOperationException("不是项目内的专业工具资源。");
            ShowEntityWorkspace(); _entityWorkspace!.OpenProjectPackageFromTree(path);
        });
    }
}