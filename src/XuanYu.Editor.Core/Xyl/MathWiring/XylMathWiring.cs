using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylMathWiring
{
    public static IReadOnlyList<XylMathWirePort> Ports(XylMathGraphNode node, IXylExecutableModel? reference)
    {
        if (node.Kind == XylMathNodeKind.Input) return [];
        if (node.Kind == XylMathNodeKind.Output) return [new(node.Name, [node.Name])];
        if (reference is not null && XylExpressionWiring.TryReadCall(node.Text, out _, out var args))
            return reference.Parameters.Select((p, i) => new XylMathWirePort(
                p.Name + " · " + (i < args.Length ? args[i] : "默认 " + Format(p.DefaultValue)),
                i < args.Length ? XylExpressionDependencies.Read(args[i]) : [],
                Argument: i, IsBoolean: p.DefaultValue.IsBoolean)).ToArray();
        if (node.Dependencies.Count > 0)
            return node.Dependencies.Select(n => new XylMathWirePort(n, [n], n)).ToArray();
        return node.Text.Trim() is "0" or "false" ? [new("表达式", [])] : [];
    }

    public static XylMathModelDefinition Connect(XylMathModelDefinition model, string source,
        XylMathGraphNode target, XylMathWirePort port, IXylExecutableModel? reference)
    {
        if (target.Kind == XylMathNodeKind.Output)
            return model with { Outputs = model.Outputs.Select(n => n == target.Name ? source : n).Distinct(StringComparer.Ordinal).ToArray() };
        if (port.IsBoolean is bool expected && SourceIsBoolean(model, source) != expected)
            throw new XylModelException("连接类型与模型参数不匹配。");
        var formula = model.Formulas.Single(f => f.Name == target.Name);
        string expression = port.Argument >= 0 ? BindArgument(formula.Expression, port.Argument, source, reference!) :
            port.Variable is string variable ? XylExpressionWiring.ReplaceVariable(formula.Expression, variable, source) : source;
        var candidate = model with { Formulas = model.Formulas.Select(f => f.Name == target.Name ? f with { Expression = expression } : f).ToArray() };
        RejectCycle(candidate, source, target.Name);
        return candidate;
    }

    private static bool SourceIsBoolean(XylMathModelDefinition model, string name) =>
        model.Inputs.FirstOrDefault(p => p.Name == name) is { } input ? input.DefaultValue.IsBoolean :
        model.Formulas.Single(f => f.Name == name).IsBoolean;

    private static string BindArgument(string expression, int index, string source, IXylExecutableModel reference)
    {
        if (!XylExpressionWiring.TryReadCall(expression, out string alias, out var arguments))
            throw new XylModelException("请选择独立的模型调用公式。");
        var args = arguments.ToList();
        while (args.Count <= index) args.Add(Format(reference.Parameters[args.Count].DefaultValue));
        args[index] = source;
        return alias + "(" + string.Join(", ", args) + ")";
    }

    private static string Format(XylValue value) => value.IsBoolean ? (value.AsBoolean() ? "true" : "false") :
        value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    private static void RejectCycle(XylMathModelDefinition candidate, string source, string target)
    {
        var dependencies = XylMathGraph.Build(candidate).Nodes.Where(n => n.Kind != XylMathNodeKind.Output)
            .ToDictionary(n => n.Name, n => n.Dependencies, StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal); var pending = new Stack<string>(); pending.Push(source);
        while (pending.TryPop(out string? name))
        {
            if (name == target) throw new XylModelException("连接会形成公式循环依赖。");
            if (visited.Add(name) && dependencies.TryGetValue(name, out var parents))
                foreach (string parent in parents) pending.Push(parent);
        }
    }
}