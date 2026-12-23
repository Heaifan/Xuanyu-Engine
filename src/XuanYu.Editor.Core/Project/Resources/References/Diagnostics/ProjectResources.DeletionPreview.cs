using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string? InspectDeletionBlock(IEnumerable<string> sources)
    {
        var paths = sources.Select(EntryPath).Distinct(ResourcePathComparer).ToArray();
        try { RequireDeletion(paths); return null; }
        catch (Exception error) when (ReferenceReadError(error))
        {
            var lines = new List<string> { error.Message };
            bool Selected(string path) => paths.Any(root => Inside(root, path));
            var links = new List<(string Source, string Target)>();
            try
            {
                var report = InspectReferences();
                links.AddRange(report.References.Where(r => !Selected(r.SourcePath) &&
                    r.TargetPath is { } target && Selected(target)).Select(r => (r.SourcePath, r.TargetPath!)));
                InspectIndependentDeletionLinks(report, Selected, links);
            }
            catch (Exception diagnostic) when (ReferenceReadError(diagnostic))
            { lines.Add("部分引用来源无法解析：" + diagnostic.Message); }
            var sourcesText = links.Distinct().OrderBy(link => link.Source, ResourcePathComparer)
                .ThenBy(link => link.Target, ResourcePathComparer).Select(link =>
                    Path.GetRelativePath(Project.RootPath, link.Source) + " → " +
                    Path.GetRelativePath(Project.RootPath, link.Target)).ToArray();
            if (sourcesText.Length > 0) { lines.Add("引用来源："); lines.AddRange(sourcesText); }
            return string.Join("\n", lines);
        }
    }

    private void InspectIndependentDeletionLinks(ProjectReferenceReport report, Func<string, bool> selected,
        List<(string Source, string Target)> links)
    {
        var nodes = ProjectCatalog.Read(Project).Descendants().Where(n => !n.IsDirectory).ToArray();
        if (!nodes.Any(n => selected(n.Path) && n.Kind is ProjectResourceKind.XysAsset or ProjectResourceKind.Vector)) return;
        var owners = nodes.Where(n => n.Kind == ProjectResourceKind.XysAsset).ToDictionary(n =>
            ReadIdentity(n.Path) ?? throw new InvalidDataException("独立资产缺少 GUID：" + n.Path), n => n.Path);
        if (owners.Count == 0) return;
        var assets = owners.ToDictionary(p => p.Key, p => ReadXysAsset(p.Value));
        var package = XysAssetAssembler.AssembleForEditing(assets);
        foreach (var pair in assets.Where(p => !selected(owners[p.Key])))
        {
            var ids = XysAssetAssembler.InspectDefinitionReferences(package, pair.Value, assets);
            foreach (var id in ids) Add(id);
            if (pair.Value.Kind == "template" && package.Templates[pair.Value.Id].Representation is { } representation)
                Add(representation.Asset);
            void Add(Guid id)
            {
                if (report.Find(id) is { } target && selected(target)) links.Add((owners[pair.Key], target));
            }
        }
    }
}