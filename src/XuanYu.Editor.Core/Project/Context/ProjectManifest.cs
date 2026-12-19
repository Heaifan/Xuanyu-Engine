using System.Text.Json.Serialization;

namespace XuanYu.Editor.Xya;

public sealed record ProjectManifest(int Version, Guid Id, string Name)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool DefaultFolderBindingsInitialized { get; init; }
    public string Description { get; init; } = "";
    public Guid? ActiveSceneId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public XylWorkspaceState? XylWorkspace { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ulong? SimulationSeed { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? EnabledMechanismIds { get; init; }
}

public sealed record XyaProject(string RootPath, ProjectManifest Manifest)
{
    public string ManifestPath => ProjectFileFormats.ManifestPath(RootPath);
}