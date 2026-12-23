namespace XuanYu.Editor.Xya;

public enum ProjectReferenceIssueKind { Identity, Read, Missing, Ambiguous, WrongType, External }

public sealed record ProjectReference(string SourcePath, Guid? TargetId, string? TargetPath, bool LegacyPath)
{
    public ProjectResourceKind? ExpectedKind { get; init; }
}
public sealed record ProjectReferenceIssue(ProjectReferenceIssueKind Kind, string Path, string Message);

public sealed record ProjectReferenceReport(IReadOnlyList<ProjectReference> References,
    IReadOnlyList<ProjectReferenceIssue> Issues, IReadOnlyList<string> Unreferenced,
    IReadOnlyDictionary<Guid, IReadOnlyList<string>> Identities)
{
    public IReadOnlyList<ProjectReference> ExperimentSources { get; init; } = [];

    public static ProjectReferenceReport Empty { get; } = new([], [], [], new Dictionary<Guid, IReadOnlyList<string>>());

    public string? Find(Guid id)
    {
        if (!Identities.TryGetValue(id, out var paths)) return null;
        if (paths.Count != 1) throw new InvalidDataException($"重复资产身份：{id:D}");
        return paths[0];
    }
}