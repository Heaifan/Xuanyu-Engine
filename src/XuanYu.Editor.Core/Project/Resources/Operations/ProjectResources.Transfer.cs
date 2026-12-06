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
        string target = Destination(parent, XylMoveName(path, name ?? Path.GetFileName(path)));
        if (target == path && File.Exists(path) && Path.GetExtension(path).Equals(XylObjectExtension, StringComparison.OrdinalIgnoreCase)) return path;
        string? sourceJson = File.Exists(path) && Path.GetExtension(target).Equals(XylObjectExtension, StringComparison.OrdinalIgnoreCase)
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

    private static string XylMoveName(string path, string name)
    {
        if (Directory.Exists(path) || !Path.GetExtension(path).Equals(XylObjectExtension, StringComparison.OrdinalIgnoreCase)) return name;
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException("请输入对象资产名称。");
        if (!Path.HasExtension(name)) return name + XylObjectExtension;
        if (!Path.GetExtension(name).Equals(XylObjectExtension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("对象资产必须保留 .xylobj 扩展名。");
        return name;
    }

    public string Copy(string source, string parent, string? name = null)
    {
        string path = EntryPath(source);
        string target = Destination(parent, name ?? Path.GetFileName(path));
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
                else CopyFile(entry.Path, next, register);
            }
        }
        catch { Directory.Delete(target, true); throw; }
    }
}