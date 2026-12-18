using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B03R01
{
    [Fact]
    public void RenamePreservesExactAstReferencesOutputsAndHistory()
    {
        var session = new XylMathEditSession();
        session.ApplySource("""
            {"name":"Rename","inputs":{"x1":3,"x10":7},"formulas":{"a":"max(x1,x10)+x1","b":"a+x10"},"outputs":["x1","b"]}
            """);
        string original = session.Source;
        Assert.True(session.RenameVariable("x1", "x"));
        Assert.Equal("max(x,x10)+x", session.Definition.Formulas[0].Expression);
        Assert.Equal(new[] { "x", "b" }, session.Definition.Outputs);
        Assert.Equal(17d, XylCompiledMathModel.Compile(session.Definition).Evaluate()["b"].AsNumber());
        Assert.Equal("x", session.LastRenames["x1"]);
        Assert.True(session.Undo()); Assert.Equal(original, session.Source); Assert.Equal("x1", session.LastRenames["x"]);
        Assert.True(session.Redo()); Assert.Equal("x", session.Definition.Inputs[0].Name);
        Assert.True(session.RenameVariable("b", "total")); Assert.Equal("total", session.Definition.Outputs[1]);
    }
    [Theory]
    [InlineData("x10")]
    [InlineData("true")]
    [InlineData("bad name")]
    public void InvalidRenameLeavesHistoryAndSourceUnchanged(string name)
    {
        var session = new XylMathEditSession(); session.ApplySource("""
            {"name":"Rename","inputs":{"x1":3,"x10":7},"formulas":{"a":"x1+x10"},"outputs":["a"]}
            """);
        string original = session.Source;
        if (name == "x10") Assert.Throws<ArgumentException>(() => session.RenameVariable("x1", name));
        else Assert.Throws<System.Text.Json.JsonException>(() => session.RenameVariable("x1", name));
        Assert.Equal(original, session.Source); Assert.True(session.Undo()); Assert.Empty(session.Definition.Inputs);
    }
    [Fact]
    public void TableRenameUsesSameAtomicAstTransaction()
    {
        var session = new XylMathEditSession(); session.ApplySource("""
            {"name":"Table","inputs":{"x1":3},"formulas":{"a":"x1*2","b":"a+x1"},"outputs":["b"]}
            """);
        string original = session.Source;
        session.ApplyTable("Table", "", [new("x", "3", "", "", false)],
            [new("a", "x1*2", "", "", false), new("total", "a+x1", "", "", false)], ["total"],
            new Dictionary<string, string> { ["x1"] = "x", ["b"] = "total" });
        Assert.Equal("a+x", session.Definition.Formulas[1].Expression);
        Assert.Equal(9d, XylCompiledMathModel.Compile(session.Definition).Evaluate()["total"].AsNumber());
        Assert.True(session.Undo()); Assert.Equal(original, session.Source);
    }
    [Fact]
    public void InvalidExpressionPreventsGuessingRename()
    {
        var session = new XylMathEditSession(); session.ApplySource("""
            {"name":"Draft","inputs":{"x1":3},"formulas":{"a":"x1+"},"outputs":["a"]}
            """);
        string original = session.Source; Assert.Throws<XylException>(() => session.RenameVariable("x1", "x"));
        Assert.Equal(original, session.Source);
    }
    [Fact]
    public void SameAssetCanBeCalledTwiceAndRenamedWithoutChangingAlias()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var definition = XylMathModelJson.Deserialize("""
            {"name":"Double","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}
            """);
        var (id, loaded) = resources.OpenXylModel(resources.CreateXylMathModel("Double", definition));
        var session = new XylMathEditSession(); session.ApplyDefinition(XylMathReferenceInsertion.Add(definition with
        { Name = "Caller", Formulas = [], Outputs = [] }, id, loaded, "Double"));
        session.ApplyDefinition(XylMathReferenceInsertion.Add(session.Definition, id, loaded, "Double"));
        Assert.Equal(id, Assert.Single(session.Definition.References).Value);
        Assert.Equal(new[] { "r1", "r2" }, session.Definition.Formulas.Select(f => f.Name));
        session.RenameVariable("r1", "a"); session.RenameVariable("r2", "b");
        var model = session.Definition;
        var a = XylMathGraph.Build(model).Nodes.Single(n => n.Name == "a");
        model = XylMathWiring.Connect(model, "x", a, Assert.Single(XylMathWiring.Ports(a, loaded)), loaded);
        var b = XylMathGraph.Build(model).Nodes.Single(n => n.Name == "b");
        model = XylMathWiring.Connect(model, "a", b, Assert.Single(XylMathWiring.Ports(b, loaded)), loaded);
        session.ApplyDefinition(model with { Formulas = [..model.Formulas, new("c", "a+b")], Outputs = ["c"] });
        var trace = session.Evaluate(resources); Assert.Equal(18d, trace.Values["c"].AsNumber());
        Assert.Equal("Double(a)", session.Definition.Formulas[1].Expression);
        session.RenameVariable("a", "mid");
        Assert.Equal("Double(mid)", session.Definition.Formulas[1].Expression);
        Assert.Equal("mid+b", session.Definition.Formulas[2].Expression);
        session.RenameVariable("x", "Double");
        Assert.Equal("Double(Double)", session.Definition.Formulas[0].Expression);
        Assert.Equal(18d, session.Evaluate(resources).Values["c"].AsNumber());
    }
}