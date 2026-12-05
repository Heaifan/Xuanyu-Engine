using XuanYu.Editor.Xyv;
using XuanYu.Render;

namespace XuanYu.Editor.Preview;

public sealed record UnitIconEntry(string Name, string Category, string SourcePath);

public sealed class UnitIconLibrary
{
    private readonly SvgAssetCatalog _catalog;
    private VectorAssetLibrary _library;
    private bool _projectBound;
    private readonly UnitIconEntry[] _presets;
    private static readonly StringComparer Paths = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private string _recentPath = "";
    private Guid? _recentId;
    public string RecentPath => _recentId is { } id ? _library.Find(id) ?? _presets[0].SourcePath : _recentPath;

    public UnitIconLibrary(SvgAssetCatalog catalog, string root)
    {
        _catalog = catalog;
        _library = VectorAssetLibrary.ForProject(root);
        var examples = Path.GetFullPath(Path.Combine(root, "assets", "vector", "Examples"));
        _presets =
        [
            Land("步兵营", "infantry.svg"), Land("坦克营", "Army/Combat/tank.svg"),
            Land("机械化步兵营", "Army/Combat/mechanized.svg"), Land("炮兵营", "Army/Combat/artillery.svg"),
            Land("工兵营", "Army/Support/engineer.svg"), Land("侦察营", "Army/Combat/recon.svg"),
            Land("通信营", "Army/Support/signals.svg"), Land("后勤营", "Army/Support/logistics.svg"),
            Land("指挥部", "Army/Support/headquarters.svg")
        ];
        _recentPath = _presets[0].SourcePath;
        UnitIconEntry Land(string name, string path) => new(name, "陆军", Path.Combine(examples, path.Replace('/', Path.DirectorySeparatorChar)));
    }

    internal void BindLibrary(VectorAssetLibrary library, bool projectBound)
    {
        _library = library; _projectBound = projectBound;
        _recentId = null; _recentPath = _presets[0].SourcePath;
    }

    public IReadOnlyList<UnitIconEntry> Search(string category, string query)
    {
        string term = query.Trim();
        IEnumerable<UnitIconEntry> entries = _presets;
        if (category is "全部" or "自定义") entries = entries.Concat(CustomEntries(term));
        return entries.Where(x => (category == "全部" || x.Category == category) &&
            (x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
             Path.GetFileNameWithoutExtension(x.SourcePath).Contains(term, StringComparison.OrdinalIgnoreCase) ||
             _library.Contains(x.SourcePath) && Path.GetRelativePath(_library.DirectoryPath,x.SourcePath).Contains(term,StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    private IEnumerable<UnitIconEntry> CustomEntries(string query)
    {
        var managed = _library.BrowseFolder(VectorAssetLibrary.Composites,query)
            .Select(path => new UnitIconEntry(Path.GetFileNameWithoutExtension(path), "自定义", path));
        if (_projectBound) return managed;
        var loaded = _catalog.LoadedEntries.Where(x => FindPreset(x.SourcePath) is null && x.Category != "Managed SVG" && File.Exists(x.SourcePath) && !_library.Contains(x.SourcePath))
            .Select(x => new UnitIconEntry(x.Name, "自定义", x.SourcePath));
        return managed.Concat(loaded).DistinctBy(x => x.SourcePath, Paths);
    }

    public string NameFor(string path) => FindPreset(Path.GetFullPath(path))?.Name ?? Path.GetFileNameWithoutExtension(path);
    internal void Remember(string path)
    {
        _recentPath = Path.GetFullPath(path);
        _recentId = _library.Contains(path) ? _library.GetOrCreateId(path) : null;
    }
    private UnitIconEntry? FindPreset(string path) => _presets.FirstOrDefault(x => Paths.Equals(x.SourcePath, path));
}