namespace XuanYu.Core.Xyl;

public sealed record XylCompositeDefinition(string Name,
    IReadOnlyList<XylModelParameter> Parameters, IReadOnlyList<XylCompositeStep> Steps,
    IReadOnlyList<XylCompositeOutput> Outputs, string Description = "");