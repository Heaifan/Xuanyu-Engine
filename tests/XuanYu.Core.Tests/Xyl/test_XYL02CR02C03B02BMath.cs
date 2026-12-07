using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed partial class test_XYL02CR02C03B02BMath
{
    private static XylCompiledMathModel Compile(string json, Func<Guid, IXylExecutableModel?>? resolve = null) =>
        XylCompiledMathModel.Compile(XylMathModelJson.Deserialize(json), resolve);

    [Fact]
    public void UnorderedFormulasComputeAndTraceIntermediates()
    {
        var model = Compile("""{"name":"M","inputs":{"x":3,"k":2},"formulas":{"c":"a*b","b":"a+4","a":"x*k"},"outputs":["c"]}""");
        Assert.Equal(60d, model.Evaluate()["c"].AsNumber());
        var trace = model.EvaluateTraced();
        Assert.True(trace.Succeeded);
        Assert.Equal(new[] { "a", "b", "c" }, trace.Outputs.Select(t => t.OutputName));
        Assert.Equal(6d, trace.Outputs[0].Trace.Value!.Value.AsNumber());
        Assert.Equal(10d, trace.Outputs[1].Trace.Value!.Value.AsNumber());
        Assert.Single(trace.Values);
        Assert.Equal(96d, model.Evaluate(new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(4) })["c"].AsNumber());
        Assert.Equal(60d, model.Evaluate()["c"].AsNumber());
    }

    [Fact]
    public void DirectInputAndBooleanOutputPreservePorts()
    {
        var model = Compile("""{"name":"M","inputs":{"x":{"value":3,"unit":"m"},"flag":true},"formulas":{"ok":{"expression":"flag && x>0","type":"boolean"}},"outputs":["x","ok"]}""");
        Assert.Equal("m", model.OutputPorts[0].Unit);
        Assert.True(model.OutputPorts[1].IsBoolean);
        Assert.Equal(3d, model.Evaluate()["x"].AsNumber());
        Assert.True(model.Evaluate()["ok"].AsBoolean());
    }

    [Fact]
    public void ModelCallsReuseBasicAndUnifiedExecutables()
    {
        var basicId = Guid.NewGuid(); var unifiedId = Guid.NewGuid();
        var basic = XylCompiledModel.Compile(new("Double", [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]));
        var unified = Compile("""{"name":"Triple","inputs":{"x":1},"formulas":{"y":"x*3"},"outputs":["y"]}""");
        var model = Compile($$$"""
            {"name":"M","inputs":{"x":3},"formulas":{"a":"Double(x)","b":"Double(a)","c":"Triple(a)+b+Double()"},"outputs":["a","b","c"],"references":{"Double":"{{{basicId:D}}}","Triple":"{{{unifiedId:D}}}"}}
            """, id => id == basicId ? basic : id == unifiedId ? unified : null);
        var trace = model.EvaluateTraced(); Assert.True(trace.Succeeded);
        Assert.Equal(6d, trace.Values["a"].AsNumber()); Assert.Equal(12d, trace.Values["b"].AsNumber());
        Assert.Equal(36d, trace.Values["c"].AsNumber());
        Assert.Equal(6d, basic.Evaluate()["y"].AsNumber());
        Assert.Equal(36d, model.Evaluate()["c"].AsNumber());
    }

    [Fact]
    public void LegacyCompositeCanBeCalledLikeAnyOtherModel()
    {
        var basicId = Guid.NewGuid(); var compositeId = Guid.NewGuid(); var stepId = Guid.NewGuid();
        var basic = XylCompiledModel.Compile(new("Double", [new("x", XylValue.FromNumber(1))], [new("y", "x*2")]));
        var composite = XylCompiledCompositeModel.Compile(new("Legacy", [new("x", XylValue.FromNumber(3))],
            [new(stepId, basicId, "Double", [new("x", new(null, "x"))])], [new("y", new(stepId, "y"))]),
            id => id == basicId ? basic : null);
        var model = Compile($$$"""
            {"name":"M","inputs":{"x":4},"formulas":{"y":"Legacy(x)+1"},"outputs":["y"],"references":{"Legacy":"{{{compositeId:D}}}"}}
            """, id => id == compositeId ? composite : null);
        Assert.Equal(9d, model.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void ModelCallInsideUnselectedBranchIsNotExecuted()
    {
        var id = Guid.NewGuid();
        var basic = XylCompiledModel.Compile(new("Inverse", [new("x", XylValue.FromNumber(1))], [new("y", "1/x")]));
        var model = Compile($$$"""
            {"name":"M","inputs":{},"formulas":{"y":"if(false,Inverse(0),7)"},"outputs":["y"],"references":{"Inverse":"{{{id:D}}}"}}
            """, key => key == id ? basic : null);
        Assert.Equal(7d, model.Evaluate()["y"].AsNumber());
    }
}