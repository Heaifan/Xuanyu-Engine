namespace XuanYu.Editor.Xya;

public sealed record ProjectManifest(int Version, Guid Id, string Name)
{
    public string Description { get; init; } = "";
    public Guid? ActiveSceneId { get; init; }
}

public sealed record XyaProject(string RootPath, ProjectManifest Manifest)
{
    public string ManifestPath => Path.Combine(RootPath, ProjectContext.ManifestFileName);
}