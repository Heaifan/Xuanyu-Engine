namespace XuanYu.Editor.Xya;

public sealed record ProjectAssetDescriptor(
    ProjectAssetKind Kind,
    string? Id,
    string Name,
    string SourcePath);