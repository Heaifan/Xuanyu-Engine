namespace XuanYu.Core.Xyl;

public sealed class XylExpression
{
    private static readonly IReadOnlyDictionary<string, XylValue> EmptyVariables =
        new Dictionary<string, XylValue>(StringComparer.Ordinal);
    internal XylNode Root { get; }

    private XylExpression(XylNode root) => Root = root;

    public static XylExpression Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new XylExpression(new XylParser(source).Parse());
    }

    public XylValue Evaluate(IReadOnlyDictionary<string, XylValue>? variables = null) =>
        Evaluate(variables ?? EmptyVariables, null);

    internal XylValue Evaluate(IReadOnlyDictionary<string, XylValue> variables,
        IReadOnlyDictionary<string, IXylExecutableModel>? models) =>
        new XylEvaluator(variables, models: models).Evaluate(Root);

    public XylTraceResult EvaluateTraced(IReadOnlyDictionary<string, XylValue>? variables = null) =>
        EvaluateTraced(variables ?? EmptyVariables, null);

    internal XylTraceResult EvaluateTraced(IReadOnlyDictionary<string, XylValue> variables,
        IReadOnlyDictionary<string, IXylExecutableModel>? models)
    {
        var entries = new List<XylTraceEntry>();
        var evaluator = new XylEvaluator(variables, entries, models);
        try
        {
            return new XylTraceResult(evaluator.Evaluate(Root), null, entries);
        }
        catch (XylException error)
        {
            return new XylTraceResult(null, error, entries);
        }
    }
}