using System.Text.Json;
using System.Text.Json.Nodes;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR01BJson
{
    private readonly Guid _modelId = Guid.NewGuid(), _stepId = Guid.NewGuid();
    private readonly XylCompiledModel _model = XylCompiledModel.Compile(new("基础",
        [new("x", XylValue.FromNumber(2)), new("flag", XylValue.FromBoolean(true))],
        [new("y", "if(flag,x*3,0)")]));

    private XylCompositeDefinition Definition() => new("组合",
        [new("input", XylValue.FromNumber(4), "m", "输入"), new("enabled", XylValue.FromBoolean(true))],
        [new(_stepId, _modelId, "实例", [new("x", new(null, "input")), new("flag", new(null, "enabled"))])],
        [new("result", new(_stepId, "y"), "m", "输出")], "组合说明");

    private IXylExecutableModel? Resolve(Guid id) => id == _modelId ? _model : null;

    [Fact]
    public void RoundTripPreservesReferencesAndEvaluates()
    {
        var original = XylCompiledCompositeModel.Compile(Definition(), Resolve);
        string json = XylCompositeJson.Serialize(original);
        var restored = XylCompositeJson.Deserialize(json, Resolve);
        Assert.Equal(json, XylCompositeJson.Serialize(restored));
        Assert.Equal(_modelId, Assert.Single(restored.Definition.Steps).ModelId);
        Assert.Equal(_stepId, Assert.Single(restored.Definition.Steps).Id);
        Assert.Equal(12d, restored.Evaluate()["result"].AsNumber());
        Assert.Equal(0d, restored.Evaluate(new Dictionary<string, XylValue>
            { ["enabled"] = XylValue.FromBoolean(false) })["result"].AsNumber());
        Assert.DoesNotContain("expression", json);
        Assert.DoesNotContain("x*3", json);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.True, document.RootElement.GetProperty("parameters")[1]
            .GetProperty("defaultValue").ValueKind);
    }

    [Fact]
    public void ParseDefinitionDoesNotResolveOrExecuteModel()
    {
        string json = XylCompositeJson.Serialize(Definition());
        var definition = XylCompositeJson.DeserializeDefinition(json);
        Assert.Equal(_modelId, definition.Steps[0].ModelId);
        Assert.Throws<XylModelException>(() => XylCompositeJson.Deserialize(json, _ => null));
    }

    [Theory]
    [InlineData("version", "9.0", "$.version")]
    [InlineData("kind", "basic", "$.kind")]
    [InlineData("extra", "x", "$.extra")]
    public void RejectsInvalidRoot(string field, string value, string path)
    {
        var node = JsonNode.Parse(XylCompositeJson.Serialize(Definition()))!.AsObject();
        node[field] = value;
        Assert.Equal(path, Assert.Throws<JsonException>(() => XylCompositeJson.DeserializeDefinition(node.ToJsonString())).Path);
    }

    [Fact]
    public void RejectsInvalidNestedGuidAndMissingSource()
    {
        var node = JsonNode.Parse(XylCompositeJson.Serialize(Definition()))!.AsObject();
        var step = node["steps"]![0]!;
        step["modelId"] = "bad";
        Assert.Equal("$.steps[0].modelId", Assert.Throws<JsonException>(() =>
            XylCompositeJson.DeserializeDefinition(node.ToJsonString())).Path);
        step["modelId"] = _modelId.ToString();
        step["bindings"]![0]!["source"]!.AsObject().Remove("stepId");
        Assert.Equal("$.steps[0].bindings[0].source.stepId", Assert.Throws<JsonException>(() =>
            XylCompositeJson.DeserializeDefinition(node.ToJsonString())).Path);
    }
}