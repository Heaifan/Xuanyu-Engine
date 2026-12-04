using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyv;

public sealed partial class VectorAssetLibrary(string directory, ProjectResources? projectResources = null)
{
    private readonly ProjectResources? _projectResources = projectResources;
    public string DirectoryPath { get; } = Path.GetFullPath(directory);
    public static VectorAssetLibrary ForProject(string root) =>
        new(Path.Combine(root, "assets", "vector", "Library"));

    public IReadOnlyList<string> Search(string query)
    {
        if (!Directory.Exists(DirectoryPath)) return [];
        string term = query.Trim();
        return Directory.EnumerateFiles(DirectoryPath, "*", SearchOption.AllDirectories)
            .Where(path => string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase))
            .Where(path => Path.GetRelativePath(DirectoryPath, path).Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public IReadOnlyList<string> Folders() => Directory.Exists(DirectoryPath)
        ? new[] { "" }.Concat(Directory.EnumerateDirectories(DirectoryPath, "*", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(DirectoryPath, p)).Order()).ToArray() : [""];

    public string CreateFolder(string parent, string name)
    {
        string path = Path.Combine(Folder(parent), Name(name));
        if (_projectResources is { } project)
        { EnsureTypedRoots(); project.CreateDirectory(Folder(parent), Path.GetFileName(path)); }
        else Directory.CreateDirectory(path);
        return Path.GetRelativePath(DirectoryPath, path);
    }

    public string Save(string name, XyvDocument document) => Save("", name, document);
    public string Save(string folder, string name, XyvDocument document)
    {
        string path = Path.Combine(Folder(folder), Name(name) + ".svg");
        if (document.Layers.Count == 0) throw new InvalidOperationException("空画布不能保存为资产。");
        document = ResolveForSave(document);
        using var data = new MemoryStream(); WriteAsset(path, document, data);
        if (_projectResources is { } project)
        { EnsureTypedRoots(); project.CreateVectorFile(path, data); }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) data.WriteTo(target);
            GetOrCreateId(path);
        }
        return path;
    }

    public void Update(string path, XyvDocument document)
    {
        path = AssetPath(path);
        if (document.Layers.Count == 0) throw new InvalidOperationException("空画布不能保存为资产。");
        var id = GetOrCreateId(path);
        document = ResolveForSave(document,id);
        using var data = new MemoryStream(); WriteAsset(path, document, data);
        if (_projectResources is { } project) project.UpdateVectorFile(path, data);
        else File.WriteAllBytes(path, data.ToArray());
        ForgetSource(id);
    }

    public bool Contains(string path)
    {
        string relative = Path.GetRelativePath(DirectoryPath, Path.GetFullPath(path));
        return relative != "." && relative != ".." && !Path.IsPathRooted(relative) &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
    private string Folder(string relative)
    {
        string path = Path.GetFullPath(Path.Combine(DirectoryPath, relative));
        if (path != DirectoryPath && !Contains(path)) throw new ArgumentException("目录超出资产库。");
        return path;
    }
    private string AssetPath(string path)
    {
        path = Path.GetFullPath(path);
        if (!Contains(path) || !string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            throw new IOException("资产不存在或不属于当前库。");
        return path;
    }
    private static string Name(string value)
    {
        value = value.Trim();
        if (value.Length == 0 || value is "." or ".." || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            value.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0 || value.EndsWith('.'))
            throw new ArgumentException("请输入合法资产名称。");
        return value;
    }
}