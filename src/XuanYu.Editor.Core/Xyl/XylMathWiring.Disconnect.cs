using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylMathWiring
{
    public static XylMathModelDefinition Disconnect(XylMathModelDefinition model, XylMathGraphNode target,
        XylMathWirePort port, IXylExecutableModel? reference, IReadOnlyList<string> dependencies,
        string? replacement = null)
    {
        if (target.Kind == XylMathNodeKind.Output)
            return model with { Outputs = model.Outputs.Where(n => n != target.Name).ToArray() };
        var formula = model.Formulas.Single(f => f.Name == target.Name);
        string expression = port.Argument >= 0
            ? ResetArgument(formula.Expression, port.Argument, reference!)
            : ReplaceDisconnectedFormula(replacement, dependencies);
        return model with { Formulas = model.Formulas.Select(f => f.Name == target.Name
            ? f with { Expression = expression } : f).ToArray() };
    }

    private static string ResetArgument(string expression, int index, IXylExecutableModel reference)
    {
        if (!XylExpressionWiring.TryReadCall(expression, out string alias, out var arguments))
            throw new XylModelException("请选择独立的模型调用公式。");
        var args = arguments.ToList();
        if (index >= args.Count) return expression;
        // 只省略最后一个实参；中间实参必须保留位置。
        if (index == args.Count - 1) args.RemoveAt(index);
        else args[index] = Format(reference.Parameters[index].DefaultValue);
        return alias + "(" + string.Join(", ", args) + ")";
    }

    private static string ReplaceDisconnectedFormula(string? expression, IReadOnlyList<string> dependencies)
    {
        if (string.IsNullOrWhiteSpace(expression)) throw new XylModelException("请修改公式以断开依赖。");
        var remaining = XylExpressionDependencies.Read(expression);
        if (dependencies.Any(remaining.Contains))
            throw new XylModelException("公式仍包含待断开的变量：" + string.Join(", ", dependencies.Where(remaining.Contains)));
        return expression;
    }

    public static XylMathModelDefinition RemoveNode(XylMathModelDefinition model, XylMathGraphNode node)
    {
        var outputs = model.Outputs.Where(n => n != node.Name).ToArray();
        return node.Kind switch
        {
            XylMathNodeKind.Input => model with { Inputs = model.Inputs.Where(p => p.Name != node.Name).ToArray(), Outputs = outputs },
            XylMathNodeKind.Output => model with { Outputs = outputs },
            _ => model with { Formulas = model.Formulas.Where(f => f.Name != node.Name).ToArray(), Outputs = outputs }
        };
    }
}