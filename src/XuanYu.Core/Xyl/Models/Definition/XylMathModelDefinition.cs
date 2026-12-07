namespace XuanYu.Core.Xyl;

public sealed record XylMathModelDefinition(string Name,
    IReadOnlyList<XylModelParameter> Inputs,
    IReadOnlyList<XylModelOutput> Formulas,
    IReadOnlyList<string> Outputs,
    IReadOnlyDictionary<string, Guid> References,
    string Description = "");