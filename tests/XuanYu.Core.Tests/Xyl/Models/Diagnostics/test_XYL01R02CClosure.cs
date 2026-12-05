using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02CClosure
{
    private const string Source = """
        {
          "version": "0.1.0",
          "name": "线性模型",
          "parameters": [{ "name": "x", "defaultValue": 30, "unit": "m" }],
          "outputs": [
            { "name": "y", "type": "float64", "expression": "2*x+10", "unit": "m" },
            { "name": "达标", "type": "boolean", "expression": "2*x+10>=70" }
          ]
        }
        """;

    [Fact]
    public void JsonRoundTripPreservesExecutionAndTrace()
    {
        var model = XylModelJson.Deserialize(Source);
        var first = model.EvaluateTraced();
        var loaded = XylModelJson.Deserialize(XylModelJson.Serialize(model));
        var second = loaded.EvaluateTraced();
        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Equal(70d, second.Values["y"].AsNumber());
        Assert.True(second.Values["达标"].AsBoolean());
        Assert.Equal("m", loaded.Definition.Outputs[0].Unit);
        Assert.Equal(first.Outputs[0].Trace.Entries.ToArray(), second.Outputs[0].Trace.Entries.ToArray());
        Assert.Equal(first.Outputs[1].Trace.Entries.ToArray(), second.Outputs[1].Trace.Entries.ToArray());
    }

    [Fact]
    public void TraceAndRuntimeOverridesAreNotSerialized()
    {
        var model = XylModelJson.Deserialize(Source);
        string before = XylModelJson.Serialize(model);
        var result = model.EvaluateTraced(new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(1) });
        Assert.Equal(12d, result.Values["y"].AsNumber());
        Assert.Equal(before, XylModelJson.Serialize(model));
        Assert.Equal(70d, XylModelJson.Deserialize(before).Evaluate()["y"].AsNumber());
    }
}