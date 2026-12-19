namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private static bool IsTypedAsset(string path)
    {
        var kind = ProjectResourceTypes.Classify(Path.GetFileName(path), false);
        return kind is ProjectResourceKind.XylObject or ProjectResourceKind.XyrWorkflow || ProjectResourceTypes.IsXylModel(kind);
    }

    private static string TypedMoveName(string path, string name)
    {
        if (Directory.Exists(path) || !IsTypedAsset(path)) return name;
        string extension = Path.GetExtension(path);
        string canonical = ProjectFileFormats.CanonicalExtension(path);
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException(canonical == XylObjectExtension
            ? "请输入对象资产名称。" : canonical == XyrWorkflowExtension ? "请输入机制资产名称。" : "请输入模型资产名称。");
        if (!Path.HasExtension(name)) return name + extension;
        if (ProjectFileFormats.CanonicalExtension(name) != canonical)
            throw new ArgumentException(canonical == XylObjectExtension
                ? "对象资产必须保留 .xyobj 扩展名。" : canonical == XyrWorkflowExtension ? $"机制资产必须保留 {extension} 扩展名。" : $"模型资产必须保留 {extension} 扩展名。");
        return name;
    }

    private static string ProtectedRenameName(string path, string name)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("请输入资源名称。");
        if (Directory.Exists(path)) return name;
        string extension = Path.GetExtension(path);
        if (IsTypedAsset(path) && !Path.HasExtension(name)) name += extension;
        if (!string.Equals(Path.GetExtension(name), extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"重命名必须保留原扩展名：{extension}");
        if (string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)))
            throw new ArgumentException("请输入文件名称。");
        return Path.ChangeExtension(name, extension.Length == 0 ? null : extension);
    }
}