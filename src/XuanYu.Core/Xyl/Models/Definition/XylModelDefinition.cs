namespace XuanYu.Core.Xyl;

public sealed record XylModelDefinition(string Name,
    IReadOnlyList<XylModelParameter> Parameters,
    IReadOnlyList<XylModelOutput> Outputs, string Description = "");