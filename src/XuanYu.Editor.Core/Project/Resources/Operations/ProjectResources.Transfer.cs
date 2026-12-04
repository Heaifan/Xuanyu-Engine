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
        string target = Destination(parent, name ?? Path.GetFileName(path));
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
            EnsureIdentity(path);
            File.Move(path, target);
            try { File.Move(AssetIdentityFile.Sidecar(path), AssetIdentityFile.Sidecar(target)); }
            catch { File.Move(target, path); throw; }
        }
        return target;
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