using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02CTrace
{
    private static XylCompiledModel Model() => XylCompiledModel.Compile(new("模型",
        [new("x", XylValue.FromNumber(2)), new("启用", XylValue.FromBoolean(true))],
        [new("y", "if(启用, x*3+1, 0)"), new("达标", "x >= 2", true)]));

    [Fact]
    public void OutputsAndNodesFollowExecutionOrder()
    {
        var result = Model().EvaluateTraced();
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(7d, result.Values["y"].AsNumber());
        Assert.True(result.Values["达标"].AsBoolean());
        Assert.Equal(new[] { "y", "达标" }, result.Outputs.Select(o => o.OutputName));
        Assert.Equal(new[] { "variable:启用", "variable:x", "literal", "Multiply",
            "literal", "Plus", "call:if" }, result.Outputs[0].Trace.Entries.Select(e => e.Operation));
        Assert.Equal(result.Values["y"], result.Outputs[0].Trace.Value);
    }

    [Theory]
    [InlineData(-2d, true, -5d, false)]
    [InlineData(0d, true, 1d, false)]
    [InlineData(2d, true, 7d, true)]
    [InlineData(4d, false, 0d, true)]
    public void TracedAndNormalEvaluationAgree(double x, bool enabled, double y, bool reached)
    {
        var model = Model();
        var inputs = new Dictionary<string, XylValue>
        {
            ["x"] = XylValue.FromNumber(x), ["启用"] = XylValue.FromBoolean(enabled)
        };
        var normal = model.Evaluate(inputs);
        var traced = model.EvaluateTraced(inputs);
        Assert.True(traced.Succeeded);
        Assert.Equal(y, traced.Values["y"].AsNumber());
        Assert.Equal(reached, traced.Values["达标"].AsBoolean());
        Assert.Equal(normal["y"], traced.Values["y"]);
        Assert.Equal(normal["达标"], traced.Values["达标"]);
        Assert.Equal(x, inputs["x"].AsNumber());
    }

    [Fact]
    public void ConditionalDoesNotTraceSkippedBranch()
    {
        var model = XylCompiledModel.Compile(new("模型", [], [new("y", "if(false, 1/0, 8)")]));
        var result = model.EvaluateTraced();
        Assert.True(result.Succeeded);
        var trace = Assert.Single(result.Outputs).Trace;
        Assert.Equal(new[] { "literal", "literal", "call:if" }, trace.Entries.Select(e => e.Operation));
        Assert.Equal(8d, result.Values["y"].AsNumber());
    }

    [Fact]
    public void RepeatedEvaluationKeepsSeparateResults()
    {
        var model = Model();
        var first = model.EvaluateTraced(new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(5) });
        var second = model.EvaluateTraced();
        Assert.Equal(16d, first.Values["y"].AsNumber());
        Assert.Equal(7d, second.Values["y"].AsNumber());
        Assert.NotSame(first.Outputs[0].Trace.Entries, second.Outputs[0].Trace.Entries);
        Assert.Equal(16d, first.Outputs[0].Trace.Entries[^1].Value.AsNumber());
    }

    [Fact]
    public void ResultCollectionsAreReadOnly()
    {
        var result = Model().EvaluateTraced();
        var values = Assert.IsAssignableFrom<IDictionary<string, XylValue>>(result.Values);
        var outputs = Assert.IsAssignableFrom<IList<XylModelOutputTrace>>(result.Outputs);
        Assert.Throws<NotSupportedException>(() => values.Clear());
        Assert.Throws<NotSupportedException>(() => outputs.Clear());
    }
}