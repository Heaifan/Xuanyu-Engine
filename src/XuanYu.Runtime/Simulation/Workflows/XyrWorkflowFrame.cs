using System.Collections.Immutable;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrWorkflowFrame
{
    private readonly Dictionary<string, XylValue> _variables;
    private readonly Dictionary<string, XylValue> _outputs = new(StringComparer.Ordinal);
    private ImmutableDictionary<string, XylValue>? _variableSnapshot;
    private ImmutableDictionary<string, XylValue>? _outputSnapshot;
    public XyrMechanismContext Context { get; }
    public IReadOnlyDictionary<string, XylValue> Variables => _variables;
    internal IReadOnlyDictionary<string, XylValue> Outputs => _outputs;
    internal IReadOnlyDictionary<string, XylValue> VariableSnapshot => _variableSnapshot!;
    internal IReadOnlyDictionary<string, XylValue> OutputSnapshot => _outputSnapshot!;
    internal XyrWorkflowTrace? Trace { get; }

    internal XyrWorkflowFrame(XyrMechanismContext context, XyrWorkflowTrace? trace = null,
        int localCapacity = 0)
    {
        Context = context; Trace = trace;
        _variables = CreateVariables(context.Inputs, localCapacity);
        if (trace is null) return;
        _variableSnapshot = ImmutableDictionary.CreateRange(StringComparer.Ordinal, _variables);
        _outputSnapshot = ImmutableDictionary<string, XylValue>.Empty.WithComparers(StringComparer.Ordinal);
    }

    public void SetVariable(string name, XylValue value)
    {
        _variables[name] = value;
        if (_variableSnapshot is { } snapshot) _variableSnapshot = snapshot.SetItem(name, value);
    }

    public void SetOutput(string name, XylValue value)
    {
        _outputs[name] = value;
        if (_outputSnapshot is { } snapshot) _outputSnapshot = snapshot.SetItem(name, value);
    }

    internal XyrMechanismResult Result() => new(_outputs);

    private static Dictionary<string, XylValue> CreateVariables(
        IReadOnlyDictionary<string, XylValue> inputs, int localCapacity)
    {
        if (localCapacity <= 1) return new(inputs, StringComparer.Ordinal);
        // 容量提示仅统计顶层赋值目标，不统计未执行的分支。
        var variables = new Dictionary<string, XylValue>(inputs.Count + localCapacity, StringComparer.Ordinal);
        foreach (var pair in inputs) variables.Add(pair.Key, pair.Value);
        return variables;
    }
}