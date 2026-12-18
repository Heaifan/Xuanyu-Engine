using Avalonia.Controls;
using XuanYu.Editor.Xyv;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private readonly Dictionary<Guid, XyvNativeScene?> _entityIconScenes = new();
    private Control? AssetThumbnail(Guid? asset, int size)
    {
        if (asset is not Guid id) return null;
        if (!_entityIconScenes.TryGetValue(id, out var scene))
        {
            try
            {
                string? path = _assetLibrary.Find(id);
                if (path is not null)
                {
                    var document = XyvDocument.CreateBlank(XyvNativeScene.Compile);
                    _assetLibrary.OpenAsset(path, document);
                    scene = document.Visual as XyvNativeScene;
                }
            }
            catch (Exception error) { Console.WriteLine($"[XYS/\u8D44\u4EA7\u56FE\u6807] {id}: {error.Message}"); }
            _entityIconScenes[id] = scene;
        }
        return scene is null ? null : new XyvThumbnail(scene) { Width = size, Height = size, IsHitTestVisible = false };
    }
    private Control EntityGlyph(XysTemplate template, int size) =>
        AssetThumbnail(template.Representation?.Asset, size) ?? PropertyGlyph("Types/model", size);
    internal void RefreshAssetIcons() => Refresh(false);
}