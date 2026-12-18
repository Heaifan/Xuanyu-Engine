namespace XuanYu.Editor.Xya;

public static class ProjectCreationPath
{
    public static string DefaultParent(string engineDirectory)
    {
        string root = Path.GetFullPath(engineDirectory);
        return Directory.GetParent(root)?.FullName ?? root;
    }

    public static string Resolve(string parent, string name)
    {
        parent = parent.Trim();
        name = name.Trim();
        if (name.Length == 0 || name is "." or ".." || name.EndsWith('.') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0)
            throw new ArgumentException("请输入合法的项目名称。");
        if (!Path.IsPathFullyQualified(parent))
            throw new ArgumentException("请选择绝对路径作为项目位置。");
        return Path.GetFullPath(Path.Combine(parent, name));
    }
}