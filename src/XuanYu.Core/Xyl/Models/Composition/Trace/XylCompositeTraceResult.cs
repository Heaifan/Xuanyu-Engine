using System.Collections.ObjectModel;

namespace XuanYu.Core.Xyl;

public sealed class XylCompositeTraceResult
{
    public IReadOnlyDictionary<string, XylValue> Values { get; }
    public IReadOnlyList<XylCompositeStepTrace> Steps { get; }
    public XylModelException? Error { get; }
    public bool Succeeded => Error is null;

    internal XylCompositeTraceResult(Dictionary<string, XylValue> values,
        List<XylCompositeStepTrace> steps, XylModelException? error)
    {
        Values = new ReadOnlyDictionary<string, XylValue>(values);
        Steps = steps.AsReadOnly();
        Error = error;
    }
}