using System.Text.Json;

namespace XuanYu.Editor.Xya;

public sealed record RecentProject(string Name, string RootPath);

public sealed class RecentProjects(string filePath)
{
    private const int Limit = 12;
    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private readonly List<RecentProject> _entries = [];
    public IReadOnlyList<RecentProject> Entries => _entries;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify),
        "XuanYu", "Editor", "recent-projects.json");

    public void Load()
    {
        if (!File.Exists(filePath)) { _entries.Clear(); return; }
        var entries = JsonSerializer.Deserialize<List<RecentProject>>(File.ReadAllText(filePath))
            ?? throw new InvalidDataException("最近项目记录格式无效。");
        if (entries.Any(e => e is null || string.IsNullOrWhiteSpace(e.Name) ||
            string.IsNullOrWhiteSpace(e.RootPath) || !Path.IsPathFullyQualified(e.RootPath)))
            throw new InvalidDataException("最近项目记录包含无效路径或名称。");
        _entries.Clear();
        _entries.AddRange(entries.DistinctBy(e => e.RootPath, PathComparer).Take(Limit));
    }

    public void Remember(XyaProject project)
    {
        _entries.RemoveAll(e => PathComparer.Equals(e.RootPath, project.RootPath));
        _entries.Insert(0, new RecentProject(project.Manifest.Name, project.RootPath));
        if (_entries.Count > Limit) _entries.RemoveAt(Limit);
        Save();
    }

    public void Update(XyaProject project)
    {
        int index = _entries.FindIndex(e => PathComparer.Equals(e.RootPath, project.RootPath));
        if (index < 0) return;
        _entries[index] = new RecentProject(project.Manifest.Name, project.RootPath);
        Save();
    }

    public void Remove(string rootPath)
    {
        if (_entries.RemoveAll(e => PathComparer.Equals(e.RootPath, rootPath)) > 0) Save();
    }

    public int PruneMissing()
    {
        int count = _entries.RemoveAll(entry => IsMissing(entry.RootPath));
        if (count > 0) Save();
        return count;
    }

    public static bool IsMissing(string rootPath)
    {
        string volume = Path.GetPathRoot(rootPath)!;
        // 磁盘或共享根不可访问时，不能据此判断项目已删除。
        if (!Directory.Exists(volume)) return false;
        try
        {
            _ = File.GetAttributes(Path.Combine(rootPath, ProjectContext.ManifestFileName));
            return false;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        { return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { return false; }
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, JsonSerializer.Serialize(_entries,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}