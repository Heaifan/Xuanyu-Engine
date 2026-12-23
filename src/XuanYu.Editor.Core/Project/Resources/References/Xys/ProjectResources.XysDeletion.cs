using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private void RequireIndependentXysDeletion(string[] paths, ProjectReferenceReport report)
    {
        bool Selected(string path) => paths.Any(root => Inside(root, path));
        var nodes = ProjectCatalog.Read(Project).Descendants().Where(n => !n.IsDirectory).ToArray();
        if (!nodes.Any(n => Selected(n.Path) && n.Kind is ProjectResourceKind.XysAsset or ProjectResourceKind.Vector)) return;
        var assets = nodes.Where(n => n.Kind == ProjectResourceKind.XysAsset && !Selected(n.Path))
            .ToDictionary(n => ReadIdentity(n.Path) ?? throw new InvalidDataException("独立资产缺少 GUID：" + n.Path),
                n => ReadXysAsset(n.Path));
        if (assets.Count == 0) return;
        var package = XysAssetAssembler.AssembleForEditing(assets);
        foreach (var template in package.Templates.Values)
            if (template.Representation is { } representation && report.Find(representation.Asset) is { } target && Selected(target))
                throw new InvalidOperationException("图形仍被独立 XYS 实体引用：" + target);
    }
}