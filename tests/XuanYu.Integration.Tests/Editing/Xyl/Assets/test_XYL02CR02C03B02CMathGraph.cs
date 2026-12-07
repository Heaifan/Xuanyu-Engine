using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B02CMathGraph
{
    private static XylMathModelDefinition Model() => new("Graph", [new("x", XylValue.FromNumber(3))],
        [new("b", "a+4"), new("a", "x*2")], ["b"], new Dictionary<string, Guid>());

    [Fact]
    public void GraphProjectsActualDependenciesAndOutput()
    {
        var graph = XylMathGraph.Build(Model());
        Assert.Equal(4, graph.Nodes.Count); Assert.Equal(3, graph.Links.Count);
        Assert.Contains(graph.Links, l => l.From.Name == "x" && l.To.Name == "a");
        Assert.Contains(graph.Links, l => l.From.Name == "a" && l.To.Name == "b");
        Assert.Contains(graph.Links, l => l.From.Name == "b" && l.To.Kind == XylMathNodeKind.Output);
        Assert.Equal(10d, XylCompiledMathModel.Compile(Model()).Evaluate()["b"].AsNumber());
    }
    [Fact]
    public void IncompleteFormulaRetainsNodeWithoutInventingLinks()
    {
        var graph = XylMathGraph.Build(Model() with { Formulas = [new("b", "x+"), new("a", "missing*2")] });
        Assert.Equal(4, graph.Nodes.Count); Assert.Single(graph.Links);
        Assert.Equal(XylMathNodeKind.Output, graph.Links[0].To.Kind);
    }
    [Fact]
    public void RealAssetInsertionReusesGuidAndCreatesIndependentCalls()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var source = Model() with { Formulas = [new("a", "x*2")], Outputs = ["a"] };
        var path = resources.CreateXylMathModel("Double", source); var (id, loaded) = resources.OpenXylModel(path);
        var first = XylMathReferenceInsertion.Add(XylMathEditSession.Blank(), id, loaded);
        var second = XylMathReferenceInsertion.Add(first, id, loaded);
        Assert.Single(second.References); Assert.Equal(id, second.References.Values.Single());
        Assert.Equal(new[] { "r1", "r2" }, second.Formulas.Select(f => f.Name));
        var definition = second with { Formulas = [second.Formulas[0] with { Expression = "Model1(4)" }, second.Formulas[1]], Outputs = ["r1", "r2"] };
        var result = resources.CompileXylMathModel(definition).Evaluate();
        Assert.Equal(8d, result["r1"].AsNumber()); Assert.Equal(6d, result["r2"].AsNumber());
        Assert.Equal(2, XylMathGraph.Build(definition).Nodes.Count(n => n.Kind == XylMathNodeKind.Reference));
        var session = new XylMathEditSession(); session.ApplyDefinition(first); session.ApplyDefinition(definition);
        Assert.True(session.Undo()); Assert.Single(session.Definition.Formulas);
        Assert.True(session.Redo()); Assert.Equal(2, session.Definition.Formulas.Count);
    }
    [Fact]
    public void MultipleOutputAssetCannotBeInsertedAsScalarCall()
    {
        var model = XylCompiledMathModel.Compile(Model() with { Outputs = ["a", "b"] });
        Assert.Throws<XylModelException>(() => XylMathReferenceInsertion.Add(XylMathEditSession.Blank(), Guid.NewGuid(), model));
    }
}