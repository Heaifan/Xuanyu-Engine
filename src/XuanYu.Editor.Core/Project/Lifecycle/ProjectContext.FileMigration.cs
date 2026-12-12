namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    private sealed record MigrationMove(string Source, string Target, string? Identity);

    public int MigrateClosedProject(string directory)
    {
        var project = ReadClosedProject(directory);
        if ((File.GetAttributes(project.RootPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("不能迁移链接指向的项目目录。");
        var moves = PlanFileMigration(project);
        foreach (var move in moves) MoveWithIdentity(move);
        return moves.Count;
    }

    private static List<MigrationMove> PlanFileMigration(XyaProject project)
    {
        var moves = new List<(string Source, string Target)>();
        foreach (var node in ProjectCatalog.Read(project).Descendants())
        {
            if (node.IsDirectory || node.Kind == ProjectResourceKind.ProjectManifest) continue;
            string next = ProjectFileFormats.CanonicalName(node.Path);
            if (next != node.Path) moves.Add((node.Path, next));
        }
        string? legacy = ProjectFileFormats.FindManifestVariant(project.RootPath, ProjectFileFormats.LegacyManifestFileName);
        if (legacy is not null)
        {
            string current = Path.Combine(project.RootPath, ManifestFileName);
            if (ProjectFileFormats.FindManifestVariant(project.RootPath, ManifestFileName) is not null)
                throw new IOException($"迁移目标已存在：{current}");
            moves.Add((legacy, current));
        }
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var targets = new HashSet<string>(comparer);
        return moves.GroupBy(move => Path.GetDirectoryName(move.Source)!, comparer)
            .SelectMany(group =>
            {
                var identities = ReadMigrationIdentities(group.Key, comparer);
                return group.Select(move => PlanMove(project.RootPath, move.Source, move.Target, targets, identities));
            }).ToList();
    }

    private static MigrationMove PlanMove(string root, string source, string target, HashSet<string> targets,
        ILookup<string, string> sidecars)
    {
        _ = ProjectResourcePaths.Existing(root, source, false);
        var identities = sidecars[Path.GetFileName(source)].Take(2).ToArray();
        if (identities.Length > 1) throw new IOException($"资产身份文件存在大小写冲突：{source}");
        string? identity = identities.FirstOrDefault();
        if (identity is not null)
            _ = AssetIdentityFile.Read(ProjectResourcePaths.Existing(root, identity, false));
        if (!targets.Add(target) || Path.Exists(target) || sidecars.Contains(Path.GetFileName(target)))
            throw new IOException($"迁移目标已存在：{target}");
        return new(source, target, identity);
    }

    private static void MoveWithIdentity(MigrationMove move)
    {
        File.Move(move.Source, move.Target);
        try
        {
            if (move.Identity is not null) File.Move(move.Identity, AssetIdentityFile.Sidecar(move.Target));
        }
        catch
        {
            File.Move(move.Target, move.Source);
            throw;
        }
    }

    private static ILookup<string, string> ReadMigrationIdentities(string directory, StringComparer comparer) =>
        Directory.EnumerateFileSystemEntries(directory)
            .Where(path => Path.GetFileName(path).EndsWith(AssetIdentityFile.Suffix, StringComparison.OrdinalIgnoreCase))
            .ToLookup(path => Path.GetFileName(path)[..^AssetIdentityFile.Suffix.Length], comparer);
}
