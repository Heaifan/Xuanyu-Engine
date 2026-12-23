namespace XuanYu.Editor.Xya;

public sealed class ProjectXylCatalog
{
    public ProjectFileNode Root { get; }
    public ProjectReferenceReport References { get; }
    public IReadOnlyList<ProjectFileNode> Assets { get; }
    public IReadOnlyDictionary<string, Guid> Identities { get; }
    private readonly ProjectDependencyTree _dependencies;

    public ProjectXylCatalog(ProjectResources resources)
    {
        var snapshot = resources.InspectResourceCatalog();
        Root = snapshot.Root; References = snapshot.References;
        Assets = Root.Descendants().Where(n => IsXyl(n.Kind)).ToArray();
        var paths = Assets.ToDictionary(n => n.Path, StringComparer.Ordinal);
        Identities = References.Identities.Where(p => p.Value.Count == 1 && paths.ContainsKey(p.Value[0]))
            .ToDictionary(p => p.Value[0], p => p.Key, StringComparer.Ordinal);
        var links = References.References.Concat(References.ExperimentSources).Where(r => paths.ContainsKey(r.SourcePath) &&
            r.TargetPath is not null && paths.TryGetValue(r.TargetPath, out var target) && IsValid(r, target))
            .ToLookup(r => r.SourcePath, r => r.TargetPath!, StringComparer.Ordinal);
        _dependencies = new(Assets.ToDictionary(n => n.Path, n => links[n.Path].ToArray(), StringComparer.Ordinal));
    }

    public static bool IsXyl(ProjectResourceKind kind) => kind is ProjectResourceKind.XylObject or
        ProjectResourceKind.XylExperiment || ProjectResourceTypes.IsXylModel(kind);

    public IReadOnlyList<ProjectDependencyTree.Branch> ProjectBranches(Func<string, bool> matches) =>
        _dependencies.BuildPhysicalEntries(matches);

    private static bool IsValid(ProjectReference reference, ProjectFileNode target) =>
        reference.ExpectedKind == ProjectResourceKind.XylObject
            ? target.Kind == ProjectResourceKind.XylObject : ProjectResourceTypes.IsXylModel(target.Kind);
}