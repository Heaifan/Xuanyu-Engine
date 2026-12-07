using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B02CMathWiring
{
    private static XylMathModelDefinition Model() => new("Wire", [new("x", XylValue.FromNumber(3)), new("x1", XylValue.FromNumber(5))],
        [new("a", "x*2+x1"), new("b", "a+4")], ["b"], new Dictionary<string, Guid>());
    private static XylMathGraphNode Node(XylMathModelDefinition model, string name, XylMathNodeKind kind) =>
        XylMathGraph.Build(model).Nodes.Single(n => n.Name == name && n.Kind == kind);

    [Fact]
    public void ReferenceArgumentWiringUpdatesRealAssetCallAndHistory()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var reference = Model() with { Formulas = [new("a", "x*2+x1")], Outputs = ["a"] };
        var (id, loaded) = resources.OpenXylModel(resources.CreateXylMathModel("Double", reference));
        var session = new XylMathEditSession(); var model = XylMathReferenceInsertion.Add(Model(), id, loaded);
        model = XylMathReferenceInsertion.Add(model, id, loaded) with { Outputs = ["r1", "r2"] }; session.ApplyDefinition(model);
        var target = Node(model, "r1", XylMathNodeKind.Reference); var ports = XylMathWiring.Ports(target, loaded);
        Assert.Equal(2, ports.Count); Assert.Empty(ports[1].Dependencies);
        session.ApplyDefinition(XylMathWiring.Connect(model, "x1", target, ports[1], loaded));
        Assert.Equal("Model1(3, x1)", session.Definition.Formulas.Single(f => f.Name == "r1").Expression);
        target = Node(session.Definition, "r1", XylMathNodeKind.Reference);
        session.ApplyDefinition(XylMathWiring.Connect(session.Definition, "a", target, XylMathWiring.Ports(target, loaded)[0], loaded));
        Assert.Equal(27d, resources.CompileXylMathModel(session.Definition).Evaluate()["r1"].AsNumber());
        Assert.Equal(11d, resources.CompileXylMathModel(session.Definition).Evaluate()["r2"].AsNumber());
        Assert.True(session.Undo()); Assert.Equal(11d, resources.CompileXylMathModel(session.Definition).Evaluate()["r1"].AsNumber());
        Assert.True(session.Redo()); Assert.Contains("Model1(a, x1)", session.Source);
        session.Save(resources, "Caller"); Assert.Equal(27d, resources.LoadXylModel(session.AssetId!.Value).Evaluate()["r1"].AsNumber());
    }
    [Fact]
    public void FormulaRewireChangesOnlyMatchingVariable()
    {
        var model = Model(); var target = Node(model, "a", XylMathNodeKind.Formula);
        var next = XylMathWiring.Connect(model, "x1", target, XylMathWiring.Ports(target, null)[0], null);
        Assert.Equal("x1*2+x1", next.Formulas[0].Expression);
        Assert.Equal(19d, XylCompiledMathModel.Compile(next).Evaluate()["b"].AsNumber());
    }
    [Fact]
    public void WiringRejectsCircularDependency()
    {
        var model = Model(); var target = Node(model, "a", XylMathNodeKind.Formula);
        Assert.Throws<XylModelException>(() => XylMathWiring.Connect(model, "b", target, XylMathWiring.Ports(target, null)[0], null));
    }
    [Fact]
    public void ZeroFormulaAndOutputCanBeConnected()
    {
        var model = Model() with { Formulas = [new("a", "0")], Outputs = ["a"] };
        var target = Node(model, "a", XylMathNodeKind.Formula);
        var next = XylMathWiring.Connect(model, "x1", target, Assert.Single(XylMathWiring.Ports(target, null)), null);
        Assert.Equal(5d, XylCompiledMathModel.Compile(next).Evaluate()["a"].AsNumber());
        target = Node(next, "a", XylMathNodeKind.Output);
        next = XylMathWiring.Connect(next, "x", target, Assert.Single(XylMathWiring.Ports(target, null)), null);
        Assert.Equal(3d, XylCompiledMathModel.Compile(next).Evaluate()["x"].AsNumber());
    }
    [Fact]
    public void DirectCallSplittingKeepsNestedArgumentsAndRejectsNonCall()
    {
        Assert.True(XylExpressionWiring.TryReadCall("(Model1(max(x, 2), (x1+3)*2))", out string alias, out var args));
        Assert.Equal("Model1", alias); Assert.Equal(new[] { "max(x, 2)", "(x1+3)*2" }, args);
        Assert.False(XylExpressionWiring.TryReadCall("Model1(x)+1", out _, out _));
    }
}