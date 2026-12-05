using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02CFailures
{
    [Theory]
    [InlineData("missing", 0)]
    [InlineData("1/0", 1)]
    [InlineData("sqrt(-1)", 0)]
    [InlineData("unknown(2)", 0)]
    public void StopsAtFirstFormulaFailure(string expression, int position)
    {
        var model = XylCompiledModel.Compile(new("模型", [],
            [new("first", "3"), new("broken", expression), new("last", "5")]));
        var result = model.EvaluateTraced();
        Assert.False(result.Succeeded);
        var error = Assert.IsType<XylModelException>(result.Error);
        Assert.Equal("broken", error.OutputName);
        Assert.Equal(position, Assert.IsType<XylException>(error.FormulaError).Position);
        Assert.Equal(3d, result.Values["first"].AsNumber());
        Assert.Single(result.Values);
        Assert.Equal(new[] { "first", "broken" }, result.Outputs.Select(o => o.OutputName));
        Assert.Same(error.FormulaError, result.Outputs[1].Trace.Error);
        var normalError = Assert.Throws<XylModelException>(() => model.Evaluate());
        Assert.Equal(normalError.Message, error.Message);
    }

    [Fact]
    public void PartialNodesAndMultilineLocationArePreserved()
    {
        const string source = "10 +\nsqrt(-1)";
        var model = XylCompiledModel.Compile(new("模型", [], [new("y", source)]));
        var result = model.EvaluateTraced();
        var trace = Assert.Single(result.Outputs).Trace;
        Assert.Empty(result.Values);
        Assert.Equal(new[] { "literal", "literal", "Minus" }, trace.Entries.Select(e => e.Operation));
        var error = Assert.IsType<XylException>(trace.Error);
        Assert.Equal(new XylSourceLocation(2, 1), error.GetLocation(source));
    }

    [Theory]
    [InlineData("unknown", false)]
    [InlineData("x", true)]
    public void BindingFailureHasNoOutputTrace(string key, bool boolean)
    {
        var model = XylCompiledModel.Compile(new("模型",
            [new("x", XylValue.FromNumber(2))], [new("y", "x")]));
        var overrides = new Dictionary<string, XylValue>
        {
            [key] = boolean ? XylValue.FromBoolean(true) : XylValue.FromNumber(1)
        };
        var result = model.EvaluateTraced(overrides);
        Assert.False(result.Succeeded);
        var error = Assert.IsType<XylModelException>(result.Error);
        Assert.Null(error.OutputName);
        Assert.Null(error.FormulaError);
        Assert.Empty(result.Outputs);
        Assert.Empty(result.Values);
        Assert.Equal(Assert.Throws<XylModelException>(() => model.Evaluate(overrides)).Message, error.Message);
        Assert.Equal(2d, model.EvaluateTraced().Values["y"].AsNumber());
    }

    [Theory]
    [InlineData("true", false)]
    [InlineData("1", true)]
    public void TypeMismatchKeepsFormulaTraceButNotOutputValue(string expression, bool boolean)
    {
        var model = XylCompiledModel.Compile(new("模型", [], [new("y", expression, boolean)]));
        var result = model.EvaluateTraced();
        Assert.False(result.Succeeded);
        var error = Assert.IsType<XylModelException>(result.Error);
        Assert.Equal("y", error.OutputName);
        Assert.Null(error.FormulaError);
        Assert.Empty(result.Values);
        var trace = Assert.Single(result.Outputs).Trace;
        Assert.True(trace.Succeeded);
        Assert.NotNull(trace.Value);
        Assert.Single(trace.Entries);
    }
}