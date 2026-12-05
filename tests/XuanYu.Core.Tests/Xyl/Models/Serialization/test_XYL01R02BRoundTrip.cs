using System.Text.Json;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02BRoundTrip
{
    [Fact]
    public void FullModelRoundTrip()
    {
        var original = XylCompiledModel.Compile(new("线性模型",
            [new("基础值", XylValue.FromNumber(30), "m", "输入值"),
             new("启用", XylValue.FromBoolean(true), Description: "开关")],
            [new("结果", "if(启用,\n 基础值*2+10, 0)", Unit: "m", Description: "计算值"),
             new("达标", "基础值 >= 30 && 启用", true)], "模型说明\n第二行"));
        string json = XylModelJson.Serialize(original);
        var restored = XylModelJson.Deserialize(json);
        Assert.Contains("线性模型", json);
        Assert.Equal(original.Definition.Name, restored.Definition.Name);
        Assert.Equal(original.Definition.Description, restored.Definition.Description);
        Assert.Equal(original.Definition.Parameters.ToArray(), restored.Definition.Parameters.ToArray());
        Assert.Equal(original.Definition.Outputs.ToArray(), restored.Definition.Outputs.ToArray());
        Assert.Equal(70d, restored.Evaluate()["结果"].AsNumber());
        Assert.True(restored.Evaluate()["达标"].AsBoolean());
        var result = restored.Evaluate(new Dictionary<string, XylValue>
        {
            ["启用"] = XylValue.FromBoolean(false)
        });
        Assert.Equal(0d, result["结果"].AsNumber());
        Assert.False(result["达标"].AsBoolean());
        Assert.Equal(json, XylModelJson.Serialize(restored));
    }

    [Fact]
    public void NativeJsonValuesAndExplicitOutputTypes()
    {
        var model = XylCompiledModel.Compile(new("类型",
            [new("x", XylValue.FromNumber(1.25)), new("flag", XylValue.FromBoolean(false))],
            [new("y", "x"), new("active", "flag", true)]));
        using var document = JsonDocument.Parse(XylModelJson.Serialize(model));
        var root = document.RootElement;
        Assert.Equal(XylModelJson.Version, root.GetProperty("version").GetString());
        var parameters = root.GetProperty("parameters");
        Assert.Equal(JsonValueKind.Number, parameters[0].GetProperty("defaultValue").ValueKind);
        Assert.Equal(JsonValueKind.False, parameters[1].GetProperty("defaultValue").ValueKind);
        var outputs = root.GetProperty("outputs");
        Assert.Equal("float64", outputs[0].GetProperty("type").GetString());
        Assert.Equal("boolean", outputs[1].GetProperty("type").GetString());
    }

    [Fact]
    public void HandwrittenJsonWithOptionalMetadataOmitted()
    {
        var model = XylModelJson.Deserialize("""
            {"version":"0.1.0","name":"手写模型","parameters":[{"name":"x","defaultValue":2}],
             "outputs":[{"name":"y","type":"float64","expression":"x^2"}]}
            """);
        Assert.Equal("", model.Definition.Description);
        Assert.Equal("", model.Definition.Parameters[0].Unit);
        Assert.Equal("", model.Definition.Parameters[0].Description);
        Assert.Equal("", model.Definition.Outputs[0].Unit);
        Assert.Equal("", model.Definition.Outputs[0].Description);
        Assert.Equal(4d, model.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void ConstantModelWithoutParameters()
    {
        var original = XylCompiledModel.Compile(new("常量", [], [new("y", "pi") ]));
        var restored = XylModelJson.Deserialize(XylModelJson.Serialize(original));
        Assert.Empty(restored.Definition.Parameters);
        Assert.Equal(Math.PI, restored.Evaluate()["y"].AsNumber());
    }
}