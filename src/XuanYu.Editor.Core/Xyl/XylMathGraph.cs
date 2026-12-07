using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public enum XylMathNodeKind { Input, Formula, Reference, Output }
public sealed record XylMathGraphNode(XylMathNodeKind Kind, string Name, string Text, string Unit,
    IReadOnlyList<string> Dependencies, IReadOnlyList<string> Aliases);
public sealed record XylMathGraphLink(XylMathGraphNode From, XylMathGraphNode To);

public sealed record XylMathGraph(IReadOnlyList<XylMathGraphNode> Nodes, IReadOnlyList<XylMathGraphLink> Links)
{
    public static XylMathGraph Build(XylMathModelDefinition model)
    {
        var nodes = new List<XylMathGraphNode>();
        foreach (var p in model.Inputs)
            nodes.Add(new(XylMathNodeKind.Input, p.Name, p.DefaultValue.IsBoolean ?
                (p.DefaultValue.AsBoolean() ? "true" : "false") : p.DefaultValue.AsNumber().ToString("R",
                    System.Globalization.CultureInfo.InvariantCulture), p.Unit, [], []));
        foreach (var f in model.Formulas) nodes.Add(Formula(f, model));
        var symbols = nodes.ToDictionary(n => n.Name, StringComparer.Ordinal);
        foreach (string name in model.Outputs)
            nodes.Add(new(XylMathNodeKind.Output, name, name, symbols[name].Unit, [name], []));
        var links = new List<XylMathGraphLink>();
        foreach (var node in nodes)
            foreach (string dependency in node.Dependencies)
                if (symbols.TryGetValue(dependency, out var source)) links.Add(new(source, node));
        return new(nodes, links);
    }
    private static XylMathGraphNode Formula(XylModelOutput f, XylMathModelDefinition model)
    {
        try
        {
            var calls = XylExpressionDependencies.ReadCalls(f.Expression).Where(model.References.ContainsKey).ToArray();
            return new(calls.Length == 0 ? XylMathNodeKind.Formula : XylMathNodeKind.Reference,
                f.Name, f.Expression, f.Unit, XylExpressionDependencies.Read(f.Expression), calls);
        }
        catch (XylException)
        { return new(XylMathNodeKind.Formula, f.Name, f.Expression, f.Unit, [], []); }
    }
}