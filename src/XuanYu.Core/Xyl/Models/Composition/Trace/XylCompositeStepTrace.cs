namespace XuanYu.Core.Xyl;

public sealed record XylCompositeStepTrace(Guid StepId, Guid ModelId, string Name,
    IReadOnlyDictionary<string, XylValue> Overrides, IReadOnlyDictionary<string, XylValue> Values,
    XylModelTraceResult? FormulaTrace, XylCompositeTraceResult? CompositeTrace, XylModelException? Error)
{
    public bool Succeeded => Error is null;
    public bool IsInlineFormula => ModelId == Guid.Empty;
}