namespace XuanYu.Core.Xyl;

public sealed class XylTraceResult
{
    public XylValue? Value { get; }
    public XylException? Error { get; }
    public IReadOnlyList<XylTraceEntry> Entries { get; }
    public bool Succeeded => Error is null;

    internal XylTraceResult(XylValue? value, XylException? error, List<XylTraceEntry> entries)
    {
        Value = value;
        Error = error;
        Entries = entries.AsReadOnly();
    }
}