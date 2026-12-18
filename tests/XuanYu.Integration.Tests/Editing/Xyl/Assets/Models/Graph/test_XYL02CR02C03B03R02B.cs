using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B03R02B
{
    private static readonly Guid Id = Guid.Parse("e2a4509e-f305-451a-ab43-6fa56427e73a");
    private static XylMathModelDefinition Caller() => XylMathModelJson.Deserialize("""
        {"name":"Caller","inputs":{"x":3,"z":4},"formulas":{"a":"Double(x,z)","b":"a+z"},"outputs":["b"],"references":{"Double":"e2a4509e-f305-451a-ab43-6fa56427e73a"}}
        """);
    private static XylCompiledMathModel Reference() => XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
        {"name":"Double","inputs":{"p":2,"q":5},"formulas":{"y":"p*q"},"outputs":["y"]}
        """));
    private static XylMathGraphNode Node(XylMathModelDefinition model, string name, XylMathNodeKind kind) =>
        XylMathGraph.Build(model).Nodes.Single(n => n.Name == name && n.Kind == kind);
    private static double Evaluate(XylMathModelDefinition model) =>
        XylCompiledMathModel.Compile(model, id => id == Id ? Reference() : null).Evaluate()["b"].AsNumber();
    [Fact]
    public void DisconnectLastArgumentUsesDefaultAndHistoryIsAtomic()
    {
        var session = new XylMathEditSession(); session.ApplyDefinition(Caller()); string before = session.Source;
        var target = Node(session.Definition, "a", XylMathNodeKind.Reference); var reference = Reference();
        var port = XylMathWiring.Ports(target, reference)[1];
        Assert.True(session.ApplyDefinition(XylMathWiring.Disconnect(session.Definition, target, port, reference, ["z"])));
        Assert.Equal("Double(x)", session.Definition.Formulas[0].Expression); Assert.Equal(19d, Evaluate(session.Definition));
        string after = session.Source; Assert.True(session.Undo()); Assert.Equal(before, session.Source);
        Assert.True(session.Redo()); Assert.Equal(after, session.Source);
    }
    [Fact]
    public void DisconnectMiddleArgumentDoesNotShiftRemainingArgument()
    {
        var model = Caller(); var target = Node(model, "a", XylMathNodeKind.Reference); var reference = Reference();
        var result = XylMathWiring.Disconnect(model, target, XylMathWiring.Ports(target, reference)[0], reference, ["x"]);
        Assert.Equal("Double(2, z)", result.Formulas[0].Expression); Assert.Equal(12d, Evaluate(result));
        Assert.Equal(Id, result.References["Double"]);
    }
    [Fact]
    public void FreeFormulaRequiresExplicitReplacementWithoutSelectedVariable()
    {
        var model = Caller(); var target = Node(model, "b", XylMathNodeKind.Formula);
        var port = XylMathWiring.Ports(target, null)[0];
        Assert.Throws<XylModelException>(() => XylMathWiring.Disconnect(model, target, port, null, ["a"], "a+1"));
        Assert.Throws<XylModelException>(() => XylMathWiring.Disconnect(model, target, port, null, ["a"]));
        var result = XylMathWiring.Disconnect(model, target, port, null, ["a"], "z*2");
        Assert.Equal(8d, Evaluate(result)); Assert.DoesNotContain("a", XylExpressionDependencies.Read(result.Formulas[1].Expression));
    }
    [Fact]
    public void DisconnectOutputLeavesSourceFormulaAndOtherOutputs()
    {
        var model = Caller() with { Outputs = ["a", "b"] }; var target = Node(model, "b", XylMathNodeKind.Output);
        var result = XylMathWiring.Disconnect(model, target, XylMathWiring.Ports(target, null)[0], null, ["b"]);
        Assert.Equal(new[] { "a" }, result.Outputs); Assert.Equal(model.Formulas, result.Formulas);
    }
    [Fact]
    public void DeleteDependencyRetainsUnresolvedDraftAndReference()
    {
        var session = new XylMathEditSession(); session.ApplyDefinition(Caller()); string before = session.Source;
        var target = Node(session.Definition, "a", XylMathNodeKind.Reference);
        Assert.True(session.ApplyDefinition(XylMathWiring.RemoveNode(session.Definition, target)));
        Assert.Single(session.Definition.Formulas); Assert.Equal("a+z", session.Definition.Formulas[0].Expression);
        Assert.Equal(Id, session.Definition.References["Double"]);
        Assert.Throws<XylModelException>(() => Evaluate(session.Definition));
        Assert.True(session.Undo()); Assert.Equal(before, session.Source); Assert.Equal(16d, Evaluate(session.Definition));
    }
    [Fact]
    public void DeleteInputAndOutputOnlyRemoveIntendedDeclarations()
    {
        var model = Caller() with { Outputs = ["x", "b"] };
        var result = XylMathWiring.RemoveNode(model, Node(model, "x", XylMathNodeKind.Input));
        Assert.Single(result.Inputs); Assert.Equal(new[] { "b" }, result.Outputs); Assert.Equal(model.Formulas, result.Formulas);
        result = XylMathWiring.RemoveNode(model, Node(model, "b", XylMathNodeKind.Output));
        Assert.Equal(new[] { "x" }, result.Outputs); Assert.Equal(model.Formulas, result.Formulas);
    }
    [Fact]
    public void LastRemainingArgumentCanBeOmitted()
    {
        var model = Caller() with { Formulas = [new("a", "Double(x)"), new("b", "a+z")] };
        var node = Node(model, "a", XylMathNodeKind.Reference); var reference = Reference();
        var result = XylMathWiring.Disconnect(model, node, XylMathWiring.Ports(node, reference)[0], reference, ["x"]);
        Assert.Equal("Double()", result.Formulas[0].Expression); Assert.Equal(14d, Evaluate(result));
    }
    [Fact]
    public void NestedArgumentResetPreservesOtherArgumentAndItsDependency()
    {
        var model = Caller() with { Formulas = [new("a", "Double(x+z,z)"), new("b", "a+z")] };
        var node = Node(model, "a", XylMathNodeKind.Reference); var reference = Reference();
        var result = XylMathWiring.Disconnect(model, node, XylMathWiring.Ports(node, reference)[0], reference, ["x"]);
        Assert.Equal("Double(2, z)", result.Formulas[0].Expression); Assert.Equal(12d, Evaluate(result));
        Assert.Equal(new[] { "z" }, XylExpressionDependencies.Read(result.Formulas[0].Expression));
    }
}