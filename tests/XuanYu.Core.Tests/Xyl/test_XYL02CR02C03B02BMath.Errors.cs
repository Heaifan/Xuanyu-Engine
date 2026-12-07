using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed partial class test_XYL02CR02C03B02BMath
{
    [Theory]
    [InlineData("{\"a\":\"b\",\"b\":\"a\"}", "循环依赖")]
    [InlineData("{\"a\":\"a+1\"}", "循环依赖")]
    [InlineData("{\"a\":\"missing+1\"}", "未定义变量")]
    [InlineData("{\"a\":\"Unknown(1)\"}", "未知函数")]
    [InlineData("{\"a\":\"sqrt(1,2)\"}", "需要 1 个参数")]
    public void InvalidDependenciesFailAtCompile(string formulas, string message)
    {
        var error = Assert.Throws<XylModelException>(() => Compile($$$"""
            {"name":"M","inputs":{},"formulas":{{{formulas}}},"outputs":["a"]}
            """));
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void TraceRetainsCompletedFormulaWhenLaterFormulaFails()
    {
        var model = Compile("""{"name":"M","inputs":{"x":0},"formulas":{"a":"x+1","b":"a/x","c":"b+1"},"outputs":["c"]}""");
        var trace = model.EvaluateTraced(); Assert.False(trace.Succeeded); Assert.Empty(trace.Values);
        Assert.Equal(new[] { "a", "b" }, trace.Outputs.Select(t => t.OutputName));
        Assert.True(trace.Outputs[0].Trace.Succeeded); Assert.False(trace.Outputs[1].Trace.Succeeded);
        Assert.Equal("b", trace.Error!.OutputName);
        Assert.Equal(trace.Error.Message, Assert.Throws<XylModelException>(() => model.Evaluate()).Message);
    }

    [Fact]
    public void OutputTypeAndInputOverrideTypeAreEnforced()
    {
        var model = Compile("""{"name":"M","inputs":{"x":1},"formulas":{"y":"x>0"},"outputs":["y"]}""");
        Assert.Contains("类型不匹配", Assert.Throws<XylModelException>(() => model.Evaluate()).Message);
        Assert.Contains("类型不匹配", Assert.Throws<XylModelException>(() => model.Evaluate(
            new Dictionary<string, XylValue> { ["x"] = XylValue.FromBoolean(true) })).Message);
    }

    [Fact]
    public void InvalidModelCallContractsAreRejected()
    {
        var id = Guid.NewGuid();
        var definition = XylMathModelJson.Deserialize($$$"""
            {"name":"M","inputs":{},"formulas":{"y":"Double(1,2)"},"outputs":["y"],"references":{"Double":"{{{id:D}}}"}}
            """);
        var basic = XylCompiledModel.Compile(new("Double", [new("x", XylValue.FromNumber(1))], [new("y", "x*2")]));
        Assert.Contains("不存在", Assert.Throws<XylModelException>(() => XylCompiledMathModel.Compile(definition)).Message);
        Assert.Contains("最多接受", Assert.Throws<XylModelException>(() => XylCompiledMathModel.Compile(definition, _ => basic)).Message);
        var two = XylCompiledModel.Compile(new("Two", [], [new("a", "1"), new("b", "2")]));
        var single = definition with { Formulas = [new("y", "Double()") ] };
        Assert.Contains("恰好一个输出", Assert.Throws<XylModelException>(() => XylCompiledMathModel.Compile(single, _ => two)).Message);
        var wrongType = definition with { Formulas = [new("y", "Double(true)")] };
        var compiled = XylCompiledMathModel.Compile(wrongType, _ => basic);
        Assert.Contains("类型不匹配", Assert.Throws<XylModelException>(() => compiled.Evaluate()).Message);
    }
}