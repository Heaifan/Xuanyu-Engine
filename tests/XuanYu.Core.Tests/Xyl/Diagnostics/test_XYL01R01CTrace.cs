using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01CTrace
{
    [Fact]
    public void CompletionOrder()
    {
        var result = XylExpression.Parse("max(10, 20) * 0.8 + 5").EvaluateTraced();
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal<XylValue?>(XylValue.FromNumber(21), result.Value);
        Assert.Equal(new[] { 4, 8, 0, 14, 12, 20, 18 }, result.Entries.Select(x => x.Position));
        Assert.Equal(new[] { "literal", "literal", "call:max", "literal", "Multiply", "literal", "Plus" },
            result.Entries.Select(x => x.Operation));
        Assert.Equal(new[] { 10d, 20d, 20d, 0.8d, 16d, 5d, 21d },
            result.Entries.Select(x => x.Value.AsNumber()));
    }

    [Theory]
    [InlineData("false && missing", "literal,And", false)]
    [InlineData("true || missing", "literal,Or", true)]
    [InlineData("if(true, false, missing)", "literal,literal,call:if", false)]
    [InlineData("if(false, missing, true)", "literal,literal,call:if", true)]
    public void SkippedBranches(string source, string operations, bool expected)
    {
        var result = XylExpression.Parse(source).EvaluateTraced();
        Assert.True(result.Succeeded);
        Assert.Equal<XylValue?>(XylValue.FromBoolean(expected), result.Value);
        Assert.Equal(operations.Split(','), result.Entries.Select(x => x.Operation));
    }

    [Fact]
    public void FailurePreservesCompletedNodes()
    {
        var result = XylExpression.Parse("10 + sqrt(-1)").EvaluateTraced();
        Assert.False(result.Succeeded);
        Assert.Null(result.Value);
        Assert.Equal(5, Assert.IsType<XylException>(result.Error).Position);
        Assert.Equal(new[] { "literal", "literal", "Minus" }, result.Entries.Select(x => x.Operation));
        Assert.Equal(new[] { 10d, 1d, -1d }, result.Entries.Select(x => x.Value.AsNumber()));
    }

    [Fact]
    public void RootFailureHasNoEntries()
    {
        var result = XylExpression.Parse("missing").EvaluateTraced();
        Assert.False(result.Succeeded);
        Assert.Equal(0, Assert.IsType<XylException>(result.Error).Position);
        Assert.Empty(result.Entries);
    }

    [Fact]
    public void ReuseProducesIndependentRecords()
    {
        var expression = XylExpression.Parse("值 * 2");
        var variables = new Dictionary<string, XylValue> { ["值"] = XylValue.FromNumber(3) };
        var first = expression.EvaluateTraced(variables);
        variables["值"] = XylValue.FromNumber(7);
        var second = expression.EvaluateTraced(variables);
        Assert.Equal<XylValue?>(XylValue.FromNumber(6), first.Value);
        Assert.Equal<XylValue?>(XylValue.FromNumber(14), second.Value);
        Assert.Equal(3d, first.Entries[0].Value.AsNumber());
        Assert.Equal(7d, second.Entries[0].Value.AsNumber());
        Assert.Equal("variable:值", first.Entries[0].Operation);
    }

    [Fact]
    public void OrdinaryEvaluationKeepsExceptionBehavior()
    {
        var expression = XylExpression.Parse("1 / 0");
        var error = Assert.Throws<XylException>(() => expression.Evaluate());
        var traced = expression.EvaluateTraced();
        Assert.Equal(error.Position, Assert.IsType<XylException>(traced.Error).Position);
        Assert.Equal(error.Message, traced.Error!.Message);
    }

    [Fact]
    public void BooleanVariableAndUnaryOperation()
    {
        var result = XylExpression.Parse("!启用").EvaluateTraced(
            new Dictionary<string, XylValue> { ["启用"] = XylValue.FromBoolean(true) });
        Assert.True(result.Succeeded);
        Assert.Equal("variable:启用", result.Entries[0].Operation);
        Assert.True(result.Entries[0].Value.AsBoolean());
        Assert.Equal("Not", result.Entries[1].Operation);
        Assert.False(result.Entries[1].Value.AsBoolean());
    }
}