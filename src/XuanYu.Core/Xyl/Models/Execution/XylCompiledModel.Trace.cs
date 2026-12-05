namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledModel
{
    public XylModelTraceResult EvaluateTraced(
        IReadOnlyDictionary<string, XylValue>? overrides = null)
    {
        var values = new Dictionary<string, XylValue>(_outputs.Length, StringComparer.Ordinal);
        var traces = new List<XylModelOutputTrace>(_outputs.Length);
        try
        {
            var variables = Bind(overrides);
            foreach (var output in _outputs)
            {
                XylValue value = TraceOutput(output.Definition, output.Expression, variables, traces);
                values.Add(output.Definition.Name, value);
            }
            return new XylModelTraceResult(values, traces, null);
        }
        catch (XylModelException error)
        {
            return new XylModelTraceResult(values, traces, error);
        }
    }

    private static XylValue TraceOutput(XylModelOutput output, XylExpression expression,
        IReadOnlyDictionary<string, XylValue> variables, List<XylModelOutputTrace> traces)
    {
        XylTraceResult trace = expression.EvaluateTraced(variables);
        traces.Add(new XylModelOutputTrace(output.Name, trace));
        if (trace.Error is { } error) throw FormulaFailure(output, error);
        return RequireOutputType(output, trace.Value!.Value);
    }
}