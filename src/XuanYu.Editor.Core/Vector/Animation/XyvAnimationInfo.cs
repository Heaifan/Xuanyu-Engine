using System.Collections.ObjectModel;

namespace XuanYu.Editor.Xyv;

public sealed record XyvAnimationInfo(
    string Kind,
    string? TargetId,
    Guid? TargetLayerId,
    string? TargetPath,
    string? AttributeName,
    string Begin,
    string? Duration,
    double? DurationSeconds,
    string CalcMode,
    IReadOnlyList<string> Values,
    ReadOnlyDictionary<string, string> Attributes,
    string SourceXml)
{
    public bool HasTarget => TargetPath is not null;
}