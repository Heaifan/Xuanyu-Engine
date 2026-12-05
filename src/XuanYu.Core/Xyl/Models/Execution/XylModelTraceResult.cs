using System.Collections.ObjectModel;

namespace XuanYu.Core.Xyl;

public sealed record XylModelOutputTrace(string OutputName, XylTraceResult Trace);

public sealed class XylModelTraceResult
{
    public IReadOnlyDictionary<string, XylValue> Values { get; }
    public IReadOnlyList<XylModelOutputTrace> Outputs { get; }
    public XylModelException? Error { get; }
    public bool Succeeded => Error is null;

    internal XylModelTraceResult(Dictionary<string, XylValue> values,
        List<XylModelOutputTrace> outputs, XylModelException? error)
    {
        Values = new ReadOnlyDictionary<string, XylValue>(values);
        Outputs = outputs.AsReadOnly();
        Error = error;
    }
}