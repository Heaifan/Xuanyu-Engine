using XuanYu.Render;
using XuanYu.Runtime;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    public XysInstantiation DeployXys(XysPackage package, string templateId, SpatialPosition position)
    {
        var assets = PrepareXysAssets(package, templateId);
        var result = World.DeployXys(package, templateId, position);
        foreach (var instance in result.Instances)
        {
            Guid id = instance.Guid;
            if (assets.TryGetValue(instance.TemplateId, out var asset))
            {
                _bridge.BindRepresentation(id, EntityRepresentationKind.Symbol, asset.Mesh);
                _bridge.SetSymbolStyle(id, asset.Style);
            }
            else _bridge.BindRepresentation(id, EntityRepresentationKind.Point, PointMesh);
            RegisterObject(id, null);
        }
        OrganizationChanged?.Invoke();
        Select(result.Instances[0].Guid);
        return result;
    }

    private Dictionary<string, (RenderMesh Mesh, BillboardStyle Style)> PrepareXysAssets(
        XysPackage package, string templateId)
    {
        var assets = new Dictionary<string, (RenderMesh, BillboardStyle)>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>();
        pending.Push(templateId);
        while (pending.TryPop(out string? id))
        {
            if (!visited.Add(id)) continue;
            var template = package.Templates[id];
            foreach (var member in template.Members) pending.Push(member.TemplateId);
            if (template.Representation is not { } representation) continue;
            string path = ManagedAssetLibrary.Find(representation.Asset) ??
                throw new InvalidOperationException($"实体 {template.Name} 的 XYA 资产不存在：{representation.Asset}");
            float size = (float)representation.Size;
            if (!float.IsFinite(size) || size <= 0)
                throw new InvalidOperationException($"实体 {template.Name} 的表现尺寸超出渲染范围。");
            var entry = RegisterSymbolAsset(path);
            assets.Add(id, (SvgAssets.Resolve(entry.Id), new BillboardStyle(size, representation.SizeMode == "pixels")));
        }
        return assets;
    }
}