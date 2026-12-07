namespace XuanYu.Editor.Xyl;

public static class XylMathAutoLayout
{
    public static IReadOnlyDictionary<XylMathGraphNode, (double X, double Y)> Arrange(
        XylMathGraph graph, Func<XylMathGraphNode, (double Width, double Height)> measure)
    {
        var sizes = graph.Nodes.ToDictionary(n => n, measure);
        var ordered = Order(graph);
        var positions = new Dictionary<XylMathGraphNode, (double X, double Y)>();
        double x = 48;
        foreach (var column in ordered.GroupBy(n => Column(n.Kind)).OrderBy(g => g.Key))
        {
            double y = 64;
            foreach (var node in column)
            {
                positions.Add(node, (x, y));
                y += sizes[node].Height + 56;
            }
            x += column.Max(n => sizes[n].Width) + 96;
        }
        return positions;
    }

    private static int Column(XylMathNodeKind kind) => kind switch
    {
        XylMathNodeKind.Input => 0,
        XylMathNodeKind.Reference => 1,
        XylMathNodeKind.Formula => 2,
        _ => 3
    };

    private static List<XylMathGraphNode> Order(XylMathGraph graph)
    {
        var pending = graph.Nodes.ToDictionary(n => n, _ => 0);
        var outgoing = graph.Links.ToLookup(l => l.From, l => l.To);
        foreach (var link in graph.Links) pending[link.To]++;
        var ready = new Queue<XylMathGraphNode>(graph.Nodes.Where(n => pending[n] == 0));
        var ordered = new List<XylMathGraphNode>();
        while (ready.TryDequeue(out var node))
        {
            ordered.Add(node);
            foreach (var target in outgoing[node])
                if (--pending[target] == 0) ready.Enqueue(target);
        }
        // 循环草稿仍可编辑；布局不改变计算诊断。
        ordered.AddRange(graph.Nodes.Except(ordered));
        return ordered;
    }
}