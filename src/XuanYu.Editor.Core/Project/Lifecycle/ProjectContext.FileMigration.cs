namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    public int MigrateClosedProject(string directory)
    {
        var project = ReadClosedProject(directory);
        if ((File.GetAttributes(project.RootPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("不能迁移链接指向的项目目录。");
        var moves = PlanFileMigration(project);
        foreach (var (source, target) in moves)
            MoveWithIdentity(source, target);
        return moves.Count;
    }

    private static List<(string Source, string Target)> PlanFileMigration(XyaProject project)
    {
        var moves = new List<(string Source, string Target)>();
        foreach (var node in ProjectCatalog.Read(project).Descendants())
        {
            if (node.IsDirectory || node.Kind == ProjectResourceKind.ProjectManifest) continue;
            string next = ProjectFileFormats.CanonicalName(node.Path);
            if (next != node.Path) moves.Add((node.Path, next));
        }
        string legacy = Path.Combine(project.RootPath, ProjectFileFormats.LegacyManifestFileName);
        if (File.Exists(legacy)) moves.Add((legacy, Path.Combine(project.RootPath, ManifestFileName)));
        var targets = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (var (source, target) in moves)
        {
            _ = ProjectResourcePaths.Existing(project.RootPath, source, false);
            string meta = AssetIdentityFile.Sidecar(source);
            if (File.Exists(meta)) _ = ProjectResourcePaths.Existing(project.RootPath, meta, false);
            if (!targets.Add(target) || Path.Exists(target) || Path.Exists(AssetIdentityFile.Sidecar(target)))
                throw new IOException($"迁移目标已存在：{target}");
        }
        return moves;
    }

    private static void MoveWithIdentity(string source, string target)
    {
        string meta = AssetIdentityFile.Sidecar(source);
        File.Move(source, target);
        try
        {
            if (File.Exists(meta)) File.Move(meta, AssetIdentityFile.Sidecar(target));
        }
        catch
        {
            File.Move(target, source);
            throw;
        }
    }
}