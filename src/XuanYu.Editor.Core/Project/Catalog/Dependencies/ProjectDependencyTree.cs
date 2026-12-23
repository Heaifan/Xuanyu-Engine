namespace XuanYu.Editor.Xya;

public sealed class ProjectDependencyTree
{
    public sealed record Branch(string Path, IReadOnlyList<Branch> Children);
    private readonly Dictionary<string, string[]> _links;
    private readonly string[] _roots;

    public ProjectDependencyTree(IReadOnlyDictionary<string, string[]> links)
    {
        _links = links.ToDictionary(p => p.Key,
            p => p.Value.Where(links.ContainsKey).Distinct(StringComparer.Ordinal).ToArray(),
            StringComparer.Ordinal);
        var referenced = _links.Values.SelectMany(v => v).ToHashSet(StringComparer.Ordinal);
        var roots = _links.Keys.Where(p => !referenced.Contains(p)).ToList();
        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var root in roots) Cover(root, covered);
        // A cyclic island must still have a physical entry in the project.
        foreach (var path in _links.Keys)
            if (covered.Add(path)) { roots.Add(path); foreach (var child in _links[path]) Cover(child, covered); }
        _roots = roots.ToArray();
    }

    public IReadOnlyList<Branch> Build(Func<string, bool> matches) =>
        _roots.Select(path => Expand(path, matches, false, new HashSet<string>(StringComparer.Ordinal)))
            .OfType<Branch>().ToArray();

    public IReadOnlyList<Branch> BuildPhysicalEntries(Func<string, bool> matches) =>
        _links.Keys.Select(path => Expand(path, matches, false, new HashSet<string>(StringComparer.Ordinal)))
            .OfType<Branch>().ToArray();

    private void Cover(string path, HashSet<string> covered)
    {
        if (!covered.Add(path)) return;
        foreach (var child in _links[path]) Cover(child, covered);
    }

    private Branch? Expand(string path, Func<string, bool> matches, bool inherited, HashSet<string> active)
    {
        bool visible = inherited || matches(path);
        if (!active.Add(path)) return visible ? new(path, []) : null;
        var children = _links[path].Select(child => Expand(child, matches, visible, active))
            .OfType<Branch>().ToArray();
        active.Remove(path);
        return visible || children.Length > 0 ? new(path, children) : null;
    }
}