using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02BValues
{
    [Theory]
    [InlineData(0d)]
    [InlineData(-1.25d)]
    [InlineData(0.1d)]
    [InlineData(1e-200d)]
    [InlineData(1e200d)]
    [InlineData(double.Epsilon)]
    [InlineData(double.MaxValue)]
    public void Float64RoundTrip(double value)
    {
        var original = XylCompiledModel.Compile(new("数值模型", [new("x", XylValue.FromNumber(value))],
            [new("y", "x")]));
        var restored = XylModelJson.Deserialize(XylModelJson.Serialize(original));
        Assert.Equal(value, restored.Definition.Parameters[0].DefaultValue.AsNumber());
        Assert.Equal(value, restored.Evaluate()["y"].AsNumber());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BooleanRoundTrip(bool value)
    {
        var original = XylCompiledModel.Compile(new("布尔模型", [new("flag", XylValue.FromBoolean(value))],
            [new("y", "flag", true)]));
        var restored = XylModelJson.Deserialize(XylModelJson.Serialize(original));
        Assert.Equal(value, restored.Definition.Parameters[0].DefaultValue.AsBoolean());
        Assert.Equal(value, restored.Evaluate()["y"].AsBoolean());
    }
}