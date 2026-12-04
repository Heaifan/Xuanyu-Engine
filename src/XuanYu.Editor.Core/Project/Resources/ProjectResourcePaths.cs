namespace XuanYu.Editor.Xya;

internal static class ProjectResourcePaths
{
    public static string Existing(string root, string path, bool directory)
    {
        string full = Path.GetFullPath(path, root);
        string relative = Path.GetRelativePath(root, full);
        if (relative == ".." || Path.IsPathRooted(relative) ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("路径超出当前项目。", nameof(path));
        string current = root;
        if (relative != ".")
            foreach (string part in relative.Split(Path.DirectorySeparatorChar))
            {
                if (part.Equals(".git", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("不能操作版本管理元数据。", nameof(path));
                current = Path.Combine(current, part);
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("项目资源不支持文件系统链接入口。");
            }
        if (directory ? !Directory.Exists(full) : !File.Exists(full))
            throw new IOException(directory ? "目录不存在。" : "文件不存在。");
        return full;
    }

    public static string FolderName(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || name is "." or ".." || name.EndsWith('.') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0 ||
            name.Equals(".git", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(AssetIdentityFile.Suffix, StringComparison.OrdinalIgnoreCase) ||
            name.Equals(ProjectContext.ManifestFileName, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请输入合法目录名称。", nameof(name));
        return name;
    }
}