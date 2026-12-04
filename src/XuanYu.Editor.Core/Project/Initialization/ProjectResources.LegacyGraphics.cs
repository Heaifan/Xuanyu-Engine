namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private sealed record LegacyGraphic(string Source, string Target, Guid? Identity);

    private List<LegacyGraphic> PlanLegacyGraphics(string libraryRoot)
    {
        string source = Path.GetFullPath(libraryRoot);
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException($"未找到原图形库：{source}");
        string targetRoot = Path.Combine(Project.RootPath, "Graphics");
        if (Inside(source, targetRoot) || Inside(Project.RootPath, source))
            throw new InvalidOperationException("追加来源必须在当前项目之外。");
        var existing = new Dictionary<Guid, string>();
        foreach (var node in ProjectCatalog.Read(Project).Descendants().Where(n => ProjectResourceTypes.CanRegister(n.Kind)))
            if (ReadRegistered(node.Path) is Guid id && !existing.TryAdd(id, node.Path))
                throw new InvalidDataException($"项目存在重复资源身份：{id:D}");
        var seen = new HashSet<Guid>();
        var result = new List<LegacyGraphic>();
        foreach (var item in InspectTree(source).Where(e => !e.Directory && Path.GetExtension(e.Path).Equals(".svg", StringComparison.OrdinalIgnoreCase)))
        {
            string relative = Path.GetRelativePath(source, item.Path);
            string target = Path.Combine(targetRoot, relative);
            Guid? id = ReadRegistered(item.Path);
            if (id is Guid sourceId)
            {
                if (!seen.Add(sourceId)) throw new InvalidDataException($"原图形库存在重复 GUID：{sourceId:D}");
                if (existing.ContainsKey(sourceId)) continue;
            }
            if (File.Exists(target) && id is null && File.ReadAllBytes(item.Path).AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                continue;
            RequireVacant(target);
            result.Add(new(item.Path, target, id));
        }
        return result;
    }

    private void CopyLegacyGraphic(LegacyGraphic entry)
    {
        string relative = Path.GetRelativePath(Project.RootPath, Path.GetDirectoryName(entry.Target)!);
        string folder = Project.RootPath;
        foreach (string part in relative.Split(Path.DirectorySeparatorChar))
            folder = EnsureStarterFolder(folder, part);
        File.Copy(entry.Source, entry.Target);
        if (entry.Identity.HasValue)
            File.Copy(AssetIdentityFile.Sidecar(entry.Source), AssetIdentityFile.Sidecar(entry.Target));
        else Register(entry.Target);
    }
}