using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02AExecutionErrors
{
    private static XylCompiledModel Model(string expression, bool isBoolean = false) =>
        XylCompiledModel.Compile(new("模型", [new("x", XylValue.FromNumber(2))],
            [new("y", expression, isBoolean)]));

    [Theory]
    [InlineData("unknown")]
    [InlineData("X")]
    public void UnknownOverride(string name)
    {
        var model = Model("x");
        Assert.Throws<XylModelException>(() => model.Evaluate(new Dictionary<string, XylValue>
        {
            [name] = XylValue.FromNumber(1)
        }));
    }

    [Fact]
    public void OverrideTypeMismatch()
    {
        var model = Model("x");
        Assert.Throws<XylModelException>(() => model.Evaluate(new Dictionary<string, XylValue>
        {
            ["x"] = XylValue.FromBoolean(true)
        }));
        Assert.Equal(2d, model.Evaluate()["y"].AsNumber());
    }

    [Theory]
    [InlineData("true", false)]
    [InlineData("1", true)]
    public void OutputTypeMismatch(string expression, bool isBoolean)
    {
        var error = Assert.Throws<XylModelException>(() => Model(expression, isBoolean).Evaluate());
        Assert.Equal("y", error.OutputName);
        Assert.Null(error.FormulaError);
    }

    [Theory]
    [InlineData("x/0", 1)]
    [InlineData("sqrt(-1)", 0)]
    [InlineData("x + missing", 4)]
    [InlineData("unknown(x)", 0)]
    public void EvaluationErrorPreservesOutputAndPosition(string expression, int position)
    {
        var error = Assert.Throws<XylModelException>(() => Model(expression).Evaluate());
        Assert.Equal("y", error.OutputName);
        Assert.Equal(position, Assert.IsType<XylException>(error.FormulaError).Position);
    }

    [Fact]
    public void ShortCircuitRemainsLazy()
    {
        var model = Model("if(x > 0, x, 1/0)");
        Assert.Equal(2d, model.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void OutputIsNotAnInputOfAnotherOutput()
    {
        var model = XylCompiledModel.Compile(new("模型", [], [new("a", "1"), new("b", "a+1")]));
        var error = Assert.Throws<XylModelException>(() => model.Evaluate());
        Assert.Equal("b", error.OutputName);
        Assert.Equal(0, Assert.IsType<XylException>(error.FormulaError).Position);
    }
}