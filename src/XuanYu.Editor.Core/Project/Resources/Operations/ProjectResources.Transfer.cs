namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string Rename(string source, string name)
    {
        string path = EntryPath(source);
        return Move(path, Path.GetDirectoryName(path)!, name);
    }

    public string Move(string source, string parent, string? name = null)
    {
        string path = EntryPath(source);
        string next = TypedMoveName(path, name ?? Path.GetFileName(path));
        if (File.Exists(path) && Path.GetExtension(path).ToLowerInvariant() == ProjectFileFormats.CanonicalExtension(path))
            next = ProjectFileFormats.CanonicalName(next);
        string target = Destination(parent, next);
        if (target == path && File.Exists(path) && IsTypedAsset(path)) return path;
        string? sourceJson = File.Exists(path) && ProjectFileFormats.CanonicalExtension(target) == XylObjectExtension
            ? XylRenamedSource(path, target) : null;
        return MoveEntry(path, target, sourceJson);
    }

    private string MoveEntry(string path, string target, string? sourceJson)
    {
        RequireTransfer(path, target);
        RequireReferenceMove(path, target);
        if (Directory.Exists(path))
        {
            var entries = InspectTree(path).ToArray();
            foreach (var entry in entries.Where(e => !e.Directory)) EnsureIdentity(entry.Path);
            Directory.Move(path, target);
        }
        else
        {
            MoveRegisteredFile(path, target, sourceJson);
        }
        return target;
    }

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

    public string Copy(string source, string parent, string? name = null)
    {
        string path = EntryPath(source);
        string next = name ?? Path.GetFileName(path);
        if (File.Exists(path) && (ProjectResourceTypes.IsXylModel(ProjectResourceTypes.Classify(Path.GetFileName(path), false)) ||
            ProjectFileFormats.CanonicalExtension(path) == XyrWorkflowExtension))
            next = TypedMoveName(path, next);
        string target = Destination(parent, File.Exists(path) ? ProjectFileFormats.CanonicalName(next) : next);
        RequireTransfer(path, target);
        CopyEntry(path, target, true);
        return target;
    }

    public void Delete(string source) => DeleteMany([source]);

    private static void EnsureIdentity(string path)
    {
        if (ReadRegistered(path) is null) AssetIdentityFile.Create(path);
    }

    private static void CopyEntry(string source, string target, bool register)
    {
        if (!Directory.Exists(source)) { CopyFile(source, target, register); return; }
        var entries = InspectTree(source).ToArray();
        Directory.CreateDirectory(target);
        try
        {
            foreach (var entry in entries)
            {
                string next = Path.Combine(target, Path.GetRelativePath(source, entry.Path));
                if (entry.Directory) Directory.CreateDirectory(next);
                else CopyFile(entry.Path, register ? ProjectFileFormats.CanonicalName(next) : next, register);
            }
        }
        catch { Directory.Delete(target, true); throw; }
    }
}