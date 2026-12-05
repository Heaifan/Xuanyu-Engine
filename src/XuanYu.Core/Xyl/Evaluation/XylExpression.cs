namespace XuanYu.Core.Xyl;

public sealed class XylExpression
{
    private static readonly IReadOnlyDictionary<string, XylValue> EmptyVariables =
        new Dictionary<string, XylValue>(StringComparer.Ordinal);
    private readonly XylNode _root;

    private XylExpression(XylNode root) => _root = root;

    public static XylExpression Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new XylExpression(new XylParser(source).Parse());
    }

    public XylValue Evaluate(IReadOnlyDictionary<string, XylValue>? variables = null) =>
        new XylEvaluator(variables ?? EmptyVariables).Evaluate(_root);

    public XylTraceResult EvaluateTraced(IReadOnlyDictionary<string, XylValue>? variables = null)
    {
        var entries = new List<XylTraceEntry>();
        var evaluator = new XylEvaluator(variables ?? EmptyVariables, entries);
        try
        {
            return new XylTraceResult(evaluator.Evaluate(_root), null, entries);
        }
        catch (XylException error)
        {
            return new XylTraceResult(null, error, entries);
        }
    }
}