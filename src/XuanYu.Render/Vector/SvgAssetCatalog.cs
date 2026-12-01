namespace XuanYu.Render;

public sealed record SvgAssetEntry(string Id, string Name, string SourcePath, string Category);

public sealed class SvgAssetCatalog
{
    private readonly Dictionary<string, SvgAssetEntry> _paths = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private readonly Dictionary<string, SvgAssetEntry> _entries = [];
    private readonly Dictionary<string, RenderMesh> _meshes = [];
    private readonly Dictionary<string, byte[]> _resolved = [];
    public IReadOnlyCollection<SvgAssetEntry> Entries => _entries.Values;
    public IEnumerable<SvgAssetEntry> LoadedEntries => _entries.Values.Where(x => _meshes.ContainsKey(x.Id));
    public int LoadedCount => _meshes.Count;

    public SvgAssetEntry Register(string path)
    {
        string full = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(full), ".svg", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("二维资产必须为 SVG 文件。", nameof(path));
        if (_paths.TryGetValue(full, out var existing)) return existing;
        return Add($"svg/{Guid.NewGuid():N}", full, "SVG");
    }
    public SvgAssetEntry RegisterManaged(string path, Guid guid, byte[]? resolved = null, byte[]? revisionSource = null)
    {
        string full = Path.GetFullPath(path);
        byte[] bytes = resolved ?? File.ReadAllBytes(full);
        string revision = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(revisionSource ?? bytes));
        string id = $"asset/{guid:N}/{revision}";
        if (_entries.TryGetValue(id, out var old))
        {
            var entry = old with { SourcePath = full, Name = Path.GetFileNameWithoutExtension(full) };
            _entries[id] = entry; _paths[full] = entry; return entry;
        }
        if (resolved is not null) _resolved[id] = resolved;
        return Add(id, full, "Managed SVG");
    }
    private SvgAssetEntry Add(string id, string path, string category)
    {
        var entry = new SvgAssetEntry(id, Path.GetFileNameWithoutExtension(path), path, category);
        _entries.Add(id, entry); _paths[path] = entry; return entry;
    }
    public SvgAssetEntry Get(string id) => _entries[id];

    public RenderMesh Resolve(string id)
    {
        if (_meshes.TryGetValue(id, out var mesh)) return mesh;
        var entry = Get(id);
        using Stream stream = _resolved.TryGetValue(id, out var bytes) ? new MemoryStream(bytes) : File.OpenRead(entry.SourcePath);
        mesh = SvgMeshReader.Read(id, stream);
        if (entry.Category == "Managed SVG") mesh = SvgMeshFit.ToContent(mesh);
        _meshes.Add(id, mesh); _resolved.Remove(id);
        return mesh;
    }
}