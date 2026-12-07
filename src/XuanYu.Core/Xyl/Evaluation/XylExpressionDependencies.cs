namespace XuanYu.Core.Xyl;

public static class XylExpressionDependencies
{
    public static IReadOnlyList<string> Read(string expression) => Read(XylExpression.Parse(expression).Root);

    public static IReadOnlyList<string> ReadCalls(string expression)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Walk(XylExpression.Parse(expression).Root, node =>
        {
            if (node is XylCall call && seen.Add(call.Name)) names.Add(call.Name);
        });
        return names.AsReadOnly();
    }

    internal static IReadOnlyList<string> Read(XylNode root)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Walk(root, node =>
        {
            if (node is XylVariable variable && seen.Add(variable.Name)) names.Add(variable.Name);
        });
        return names.AsReadOnly();
    }

    internal static void Walk(XylNode node, Action<XylNode> visit)
    {
        visit(node);
        switch (node)
        {
            case XylUnary unary: Walk(unary.Operand, visit); break;
            case XylBinary binary:
                Walk(binary.Left, visit); Walk(binary.Right, visit); break;
            case XylCall call:
                foreach (var arg in call.Arguments) Walk(arg, visit);
                break;
        }
    }
}