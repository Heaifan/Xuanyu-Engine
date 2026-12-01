namespace XuanYu.Editor.Xyv;

public sealed partial class VectorAssetLibrary
{
    private static string Sidecar(string path) => path + ".asset-id";
    public Guid GetOrCreateId(string path)
    {
        path = AssetPath(path);
        string meta = Sidecar(path);
        if (File.Exists(meta)) return ReadId(meta);
        var id = Guid.NewGuid(); File.WriteAllText(meta, id.ToString("D")); return id;
    }
    public bool HasIdentity(string path, Guid id) => File.Exists(path) && File.Exists(Sidecar(path)) && ReadId(Sidecar(path)) == id;
    public string? Find(Guid id)
    {
        var matches = Search("").Where(p => File.Exists(Sidecar(p)) && ReadId(Sidecar(p)) == id).Take(2).ToArray();
        if (matches.Length > 1) throw new InvalidDataException($"重复资产身份：{id}");
        return matches.FirstOrDefault();
    }
    public string Move(string path, string folder, string name)
    {
        path = AssetPath(path);
        RequireSameLibrary(FolderOf(path), folder);
        string target = Path.Combine(Folder(folder), Name(name) + ".svg");
        if (string.Equals(path, target, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) return path;
        GetOrCreateId(path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (File.Exists(target) || File.Exists(Sidecar(target))) throw new IOException("目标资产已存在。");
        File.Move(path, target);
        try { File.Move(Sidecar(path), Sidecar(target)); }
        catch { File.Move(target, path); throw; }
        return target;
    }
    public void Delete(string path)
    {
        path = AssetPath(path);
        var id = GetOrCreateId(path);
        if (ReferencingAssets(id).Count > 0)
            throw new InvalidOperationException("该资产仍被复合符号引用，请先解除引用。");
        File.Delete(path); File.Delete(Sidecar(path)); ForgetSource(id);
    }
    public string MoveFolder(string folder, string parent, string name)
    {
        if (string.IsNullOrEmpty(folder) || IsTypedRoot(folder)) throw new InvalidOperationException("不能移动根目录。");
        RequireSameLibrary(folder, parent);
        string source = Folder(folder), target = Path.Combine(Folder(parent), Name(name));
        if (string.Equals(source, target, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) return folder;
        foreach (string path in Search("").Where(p => IsUnder(source, p))) GetOrCreateId(path);
        Directory.Move(source, target);
        return Path.GetRelativePath(DirectoryPath, target);
    }
    public void DeleteEmptyFolder(string folder)
    {
        if (string.IsNullOrEmpty(folder) || IsTypedRoot(folder)) throw new InvalidOperationException("不能删除根目录。");
        Directory.Delete(Folder(folder));
    }
    private static bool IsUnder(string folder, string path) => Path.GetRelativePath(folder, path)
        .Split(Path.DirectorySeparatorChar)[0] != ".." && !Path.IsPathRooted(Path.GetRelativePath(folder, path));
    private static Guid ReadId(string path) => Guid.TryParse(File.ReadAllText(path), out var id) && id != Guid.Empty
        ? id : throw new InvalidDataException($"无效资产身份：{path}");
}