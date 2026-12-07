using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR01BTrace
{
    private static XylValue Number(double value) => XylValue.FromNumber(value);

    [Fact]
    public void NestedTracePreservesExecutionOrderAndFormulaDetails()
    {
        Guid baseId = Guid.NewGuid(), innerId = Guid.NewGuid(), a = Guid.NewGuid(), b = Guid.NewGuid();
        Guid outerStep = Guid.NewGuid();
        var model = XylCompiledModel.Compile(new("翻倍", [new("x", Number(1))], [new("y", "x*2")]));
        var inner = XylCompiledCompositeModel.Compile(new("内层", [new("input", Number(3))],
            [new(b, baseId, "后", [new("x", new(a, "y"))]), new(a, baseId, "前", [new("x", new(null, "input"))])],
            [new("result", new(b, "y"))]), id => id == baseId ? model : null);
        var outer = XylCompiledCompositeModel.Compile(new("外层", [],
            [new(outerStep, innerId, "嵌套", [])], [new("result", new(outerStep, "result"))]),
            id => id == innerId ? inner : null);
        var trace = outer.EvaluateTraced();
        Assert.True(trace.Succeeded);
        Assert.Equal(outer.Evaluate()["result"].AsNumber(), trace.Values["result"].AsNumber());
        Assert.Equal(12d, trace.Values["result"].AsNumber());
        var nested = Assert.Single(trace.Steps).CompositeTrace!;
        Assert.Equal(new[] { a, b }, nested.Steps.Select(s => s.StepId));
        Assert.Equal(6d, nested.Steps[1].Overrides["x"].AsNumber());
        Assert.Equal(12d, nested.Steps[1].FormulaTrace!.Values["y"].AsNumber());
        Assert.Single(nested.Steps[1].FormulaTrace!.Outputs);
    }

    [Fact]
    public void FailureRetainsExecutedStepsAndSkipsDependentSteps()
    {
        Guid modelId = Guid.NewGuid(), a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid();
        var model = XylCompiledModel.Compile(new("倒数", [new("x", Number(2))], [new("y", "1/x")]));
        var composite = XylCompiledCompositeModel.Compile(new("失败测试", [new("zero", Number(0))],
            [new(a, modelId, "成功", []), new(b, modelId, "失败", [new("x", new(null, "zero"))]),
             new(c, modelId, "不执行", [new("x", new(b, "y"))])], [new("result", new(c, "y"))]),
            id => id == modelId ? model : null);
        var trace = composite.EvaluateTraced();
        Assert.False(trace.Succeeded);
        Assert.Empty(trace.Values);
        Assert.Equal(new[] { a, b }, trace.Steps.Select(s => s.StepId));
        Assert.True(trace.Steps[0].Succeeded);
        Assert.Equal(0.5d, trace.Steps[0].Values["y"].AsNumber());
        Assert.False(trace.Steps[1].Succeeded);
        Assert.False(trace.Steps[1].FormulaTrace!.Succeeded);
        Assert.Contains("失败", trace.Error!.Message);
        Assert.Equal(Assert.Throws<XylModelException>(() => composite.Evaluate()).Message, trace.Error!.Message);
        var invalid = composite.EvaluateTraced(new Dictionary<string, XylValue> { ["missing"] = Number(1) });
        Assert.False(invalid.Succeeded);
        Assert.Empty(invalid.Steps);
    }
}