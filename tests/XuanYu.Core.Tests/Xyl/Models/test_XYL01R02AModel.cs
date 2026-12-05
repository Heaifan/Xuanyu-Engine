using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02AModel
{
    private static XylModelDefinition Linear() => new("线性模型",
        [new("a", XylValue.FromNumber(2)), new("b", XylValue.FromNumber(10)),
         new("x", XylValue.FromNumber(30), "m", "输入")],
        [new("y", "a*x+b", Unit: "m"), new("达标", "a*x+b >= 70", true)], "测试模型");

    [Fact]
    public void DefaultsAndMultipleOutputs()
    {
        var result = XylCompiledModel.Compile(Linear()).Evaluate();
        Assert.Equal(70d, result["y"].AsNumber());
        Assert.True(result["达标"].AsBoolean());
        Assert.Equal(2, result.Count);
    }

    [Theory]
    [InlineData(0d, 10d, false)]
    [InlineData(10d, 30d, false)]
    [InlineData(30d, 70d, true)]
    [InlineData(40d, 90d, true)]
    public void RepeatedEvaluation(double x, double expected, bool reached)
    {
        var model = XylCompiledModel.Compile(Linear());
        var values = new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(x) };
        var first = model.Evaluate(values);
        var second = model.Evaluate();
        Assert.Equal(expected, first["y"].AsNumber());
        Assert.Equal(reached, first["达标"].AsBoolean());
        Assert.Equal(70d, second["y"].AsNumber());
        Assert.NotSame(first, second);
        Assert.Equal(x, values["x"].AsNumber());
    }

    [Fact]
    public void BooleanParameterAndChineseIdentifier()
    {
        var model = XylCompiledModel.Compile(new("开关模型",
            [new("启用", XylValue.FromBoolean(false)), new("基础值", XylValue.FromNumber(5))],
            [new("结果", "if(启用, 基础值*2, 0)")]));
        Assert.Equal(0d, model.Evaluate()["结果"].AsNumber());
        Assert.Equal(10d, model.Evaluate(new Dictionary<string, XylValue>
        {
            ["启用"] = XylValue.FromBoolean(true)
        })["结果"].AsNumber());
    }

    [Fact]
    public void ConstantModelWithoutParameters()
    {
        var model = XylCompiledModel.Compile(new("常量", [], [new("result", "2*pi")]));
        Assert.Equal(2 * Math.PI, model.Evaluate()["result"].AsNumber(), 12);
    }

    [Fact]
    public void DefinitionSnapshotIsIndependent()
    {
        var parameters = new List<XylModelParameter> { new("x", XylValue.FromNumber(2)) };
        var outputs = new List<XylModelOutput> { new("y", "x+1") };
        var model = XylCompiledModel.Compile(new("原始", parameters, outputs));
        parameters[0] = new("x", XylValue.FromNumber(100));
        outputs.Clear();
        Assert.Equal(3d, model.Evaluate()["y"].AsNumber());
        Assert.Single(model.Definition.Parameters);
        Assert.Single(model.Definition.Outputs);
    }

    [Fact]
    public void MetadataIsPreserved()
    {
        var model = XylCompiledModel.Compile(Linear());
        Assert.Equal("线性模型", model.Definition.Name);
        Assert.Equal("测试模型", model.Definition.Description);
        Assert.Equal("输入", model.Definition.Parameters[2].Description);
        Assert.Equal("m", model.Definition.Outputs[0].Unit);
    }
}