using XuanYu.Editor.Xys;
using XuanYu.Editor.Xya;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Dictionary<string, string> _independentPaths = new(StringComparer.Ordinal);

    private XysAssetWorkspace BuildIndependentWorkspace(ProjectResources resources, Guid id, XysAssetEditDocument document)
    {
        var assets = new Dictionary<Guid, XysAssetDocument>();
        var paths = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var node in ProjectCatalog.Read(resources.Project).Descendants()
            .Where(n => n.Kind == ProjectResourceKind.XysAsset))
        {
            var identity = resources.ReadIdentity(node.Path)
                ?? throw new InvalidOperationException("独立资产缺少 GUID：" + node.Path);
            var asset = identity == id ? document.Asset : resources.ReadXysAsset(node.Path);
            assets.Add(identity, asset); paths.Add(asset.Id, node.Path);
        }
        var workspace = new XysAssetWorkspace(id, document, assets);
        _independentPaths = paths; return workspace;
    }

    private void SelectIndependentDefinition(XysAssetDocument asset)
    {
        _section = XysAssetAssembler.EditingSection(asset.Kind); _resource = asset.Id;
        _mode = asset.Kind switch
        {
            "component" => 1,
            "template" => _document.Package.Templates[asset.Id].Members.Count > 0 ? 3 : 2,
            _ => 0
        };
        _field = _v2Field = _sourcePropertyKey = "";
    }

    private bool TryNavigateIndependent(string id)
    {
        if (!HasIndependentAsset || _independent!.Asset.Id == id) return false;
        if (_independentPaths.TryGetValue(id, out var path))
            OpenIndependentAsset(path, _independentCommands!);
        return true;
    }
}