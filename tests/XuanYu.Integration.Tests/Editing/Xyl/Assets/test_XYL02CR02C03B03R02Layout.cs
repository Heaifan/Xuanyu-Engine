using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B03R02Layout
{
    private static XylMathModelDefinition Model() => XylMathModelJson.Deserialize("""
        {"name":"Layout","inputs":{"x":3,"z":4},"formulas":{"c":"a+b","b":"a*2","a":"x*2","d":"z+1"},"outputs":["c","d"]}
        """);
    private static (double Width, double Height) Measure(XylMathGraphNode n) =>
        n.Kind == XylMathNodeKind.Input ? (140, 80) : (195, 125);

    [Fact]
    public void InputsFormulasAndOutputsUseSeparateColumns()
    {
        var graph = XylMathGraph.Build(Model()); var positions = XylMathAutoLayout.Arrange(graph, Measure);
        var inputs = graph.Nodes.Where(n => n.Kind == XylMathNodeKind.Input).ToArray();
        var formulas = graph.Nodes.Where(n => n.Kind == XylMathNodeKind.Formula).ToArray();
        var outputs = graph.Nodes.Where(n => n.Kind == XylMathNodeKind.Output).ToArray();
        Assert.Single(formulas.Select(n => positions[n].X).Distinct());
        Assert.True(inputs.Max(n => positions[n].X + Measure(n).Width) < formulas.Min(n => positions[n].X));
        Assert.True(formulas.Max(n => positions[n].X + Measure(n).Width) < outputs.Min(n => positions[n].X));
        var a = formulas.Single(n => n.Name == "a"); var b = formulas.Single(n => n.Name == "b");
        Assert.True(positions[a].Y < positions[b].Y);
        Assert.Single(graph.Nodes.Where(n => n.Kind == XylMathNodeKind.Output).Select(n => positions[n].X).Distinct());
        Assert.Single(graph.Nodes.Where(n => n.Kind == XylMathNodeKind.Input).Select(n => positions[n].X).Distinct());
    }
    [Fact]
    public void ActualDimensionsKeepCardsApartAndLayoutIsStable()
    {
        var graph = XylMathGraph.Build(Model()); var first = XylMathAutoLayout.Arrange(graph, Measure);
        var second = XylMathAutoLayout.Arrange(graph, Measure);
        foreach (var node in graph.Nodes) Assert.Equal(first[node], second[node]);
        foreach (var column in graph.Nodes.GroupBy(n => first[n].X))
        {
            var nodes = column.OrderBy(n => first[n].Y).ToArray();
            for (int i = 1; i < nodes.Length; i++)
                Assert.True(first[nodes[i - 1]].Y + Measure(nodes[i - 1]).Height < first[nodes[i]].Y);
        }
    }
    [Fact]
    public void EmptyGraphAndUnresolvedDraftCanBeArranged()
    {
        Assert.Empty(XylMathAutoLayout.Arrange(new([], []), Measure));
        var graph = XylMathGraph.Build(Model() with { Formulas = [new("c", "missing+1"), new("d", "d+1")] });
        Assert.Equal(graph.Nodes.Count, XylMathAutoLayout.Arrange(graph, Measure).Count);
    }
    [Fact]
    public void LayoutDoesNotMutateModelOrEvaluation()
    {
        var session = new XylMathEditSession(); session.ApplyDefinition(Model()); string source = session.Source;
        var graph = XylMathGraph.Build(session.Definition); _ = XylMathAutoLayout.Arrange(graph, Measure);
        Assert.Equal(source, session.Source);
        Assert.Equal(18d, XylCompiledMathModel.Compile(session.Definition).Evaluate()["c"].AsNumber());
    }
    [Fact]
    public void RepeatedModelCallsAreIndependentNodes()
    {
        var model = XylMathModelJson.Deserialize("""
            {"name":"Caller","inputs":{"x":3},"formulas":{"a":"Double(x)","b":"Double(a)","c":"a+b"},"outputs":["c"],"references":{"Double":"e2a4509e-f305-451a-ab43-6fa56427e73a"}}
            """);
        var graph = XylMathGraph.Build(model); var positions = XylMathAutoLayout.Arrange(graph, Measure);
        var a = graph.Nodes.Single(n => n.Name == "a"); var b = graph.Nodes.Single(n => n.Name == "b");
        Assert.Equal(XylMathNodeKind.Reference, a.Kind); Assert.Equal(XylMathNodeKind.Reference, b.Kind);
        Assert.Equal(positions[a].X, positions[b].X);
        Assert.True(positions[a].Y + Measure(a).Height < positions[b].Y);
        var input = graph.Nodes.Single(n => n.Kind == XylMathNodeKind.Input);
        var formula = graph.Nodes.Single(n => n.Kind == XylMathNodeKind.Formula);
        Assert.True(positions[input].X < positions[a].X && positions[b].X < positions[formula].X);
        Assert.Single(model.References);
    }
}