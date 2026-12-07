namespace XuanYu.Core.Xyl;

public static class XylExpressionDependencies
{
    public static IReadOnlyList<string> Read(string expression)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Visit(new XylParser(expression).Parse(), names, seen);
        return names.AsReadOnly();
    }
    private static void Visit(XylNode node, List<string> names, HashSet<string> seen)
    {
        switch (node)
        {
            case XylVariable variable:
                if (seen.Add(variable.Name)) names.Add(variable.Name);
                break;
            case XylUnary unary: Visit(unary.Operand, names, seen); break;
            case XylBinary binary:
                Visit(binary.Left, names, seen); Visit(binary.Right, names, seen); break;
            case XylCall call:
                foreach (var arg in call.Arguments) Visit(arg, names, seen);
                break;
        }
    }
}