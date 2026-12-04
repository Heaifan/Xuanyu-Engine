namespace XuanYu.Editor.Xya;

public sealed record ProjectManifest(int Version, Guid Id, string Name);

public sealed record XyaProject(string RootPath, ProjectManifest Manifest)
{
    public string ManifestPath => Path.Combine(RootPath, ProjectContext.ManifestFileName);
}