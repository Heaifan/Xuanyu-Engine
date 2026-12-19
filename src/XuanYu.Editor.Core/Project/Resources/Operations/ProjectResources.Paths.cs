namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private string EntryPath(string source)
    {
        string full = Path.GetFullPath(source, Project.RootPath);
        bool directory = Directory.Exists(full);
        full = ProjectResourcePaths.Existing(Project.RootPath, full, directory);
        if (SamePath(full, Project.RootPath)) throw new ArgumentException("不能操作项目根目录。");
        if (!directory) RequireOrdinaryName(Path.GetFileName(full));
        return full;
    }

    private static string RequireOrdinaryName(string name) => ProjectResourcePaths.FolderName(name);

    private string Destination(string parent, string name)
    {
        string directory = ProjectResourcePaths.Existing(Project.RootPath, parent, true);
        return Path.Combine(directory, RequireOrdinaryName(name));
    }

    private static bool SamePath(string a, string b) => Path.GetRelativePath(a, b) == ".";

    private static bool Inside(string root, string path)
    {
        string relative = Path.GetRelativePath(root, path);
        return relative != ".." && !Path.IsPathRooted(relative) &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    private static void RequireVacant(string target)
    {
        if (Path.Exists(target) || Path.Exists(AssetIdentityFile.Sidecar(target)))
            throw new IOException($"目标名称已存在：{Path.GetFileName(target)}");
    }

    private static void RequireTransfer(string source, string target)
    {
        if (SamePath(source, target) || (Directory.Exists(source) && Inside(source, target)))
            throw new ArgumentException("不能将资源移动或复制到自身或其子目录。");
        RequireVacant(target);
    }

    private static IEnumerable<(string Path, bool Directory)> InspectTree(string source)
    {
        foreach (var entry in new DirectoryInfo(source).EnumerateFileSystemInfos())
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0 ||
                entry.Name.Equals(".git", StringComparison.OrdinalIgnoreCase))
                throw new IOException($"目录包含受保护入口：{entry.FullName}");
            if (entry is FileInfo && entry.Name == FolderBindingFile.Name)
            {
                _ = FolderBindingFile.Read(source);
                continue;
            }
            if (entry is FileInfo && entry.Name.EndsWith(AssetIdentityFile.Suffix, StringComparison.OrdinalIgnoreCase))
            {
                string owner = entry.FullName[..^AssetIdentityFile.Suffix.Length];
                if (!File.Exists(owner)) throw new IOException($"发现孤立身份文件：{entry.FullName}");
                continue;
            }
            RequireOrdinaryName(entry.Name);
            bool directory = entry is DirectoryInfo;
            yield return (entry.FullName, directory);
            if (directory)
                foreach (var child in InspectTree(entry.FullName)) yield return child;
        }
    }
}