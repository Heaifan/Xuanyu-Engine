using System.Text.Json;
using System.Text.Json.Nodes;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02AR03JsonErrors
{
    private static JsonObject Sample() => JsonNode.Parse("""
        {"version":"0.1.0","name":"实验","objects":[
          {"id":"10000000-0000-0000-0000-000000000001","name":"甲","properties":[
            {"id":"20000000-0000-0000-0000-000000000001","name":"速度","value":5}]}],
         "model":{"version":"0.1.0","name":"模型","parameters":[{"name":"x","defaultValue":0}],
           "outputs":[{"name":"y","type":"float64","expression":"x*2"}]},
         "bindings":[{"parameterName":"x","objectId":"10000000-0000-0000-0000-000000000001",
           "propertyId":"20000000-0000-0000-0000-000000000001"}]}
        """)!.AsObject();

    [Fact]
    public void HandwrittenJsonWithOptionalMetadataOmitted()
    {
        var experiment = XylExperimentJson.Deserialize(Sample().ToJsonString());
        var item = Assert.Single(experiment.Objects.Objects);
        var property = Assert.Single(item.Properties);
        Assert.Equal("", experiment.Description);
        Assert.Equal("", item.Description);
        Assert.Equal("", property.Unit);
        Assert.Equal(10d, experiment.Evaluate()["y"].AsNumber());
    }

    [Theory]
    [InlineData("version", "9.9.9", "$.version")]
    [InlineData("objects", "invalid", "$.objects")]
    [InlineData("extra", "invalid", "$.extra")]
    public void InvalidRootFields(string field, string value, string path)
    {
        var root = Sample();
        root[field] = value;
        var error = Assert.Throws<JsonException>(() => XylExperimentJson.Deserialize(root.ToJsonString()));
        Assert.Equal(path, error.Path);
    }

    [Fact]
    public void InvalidNestedValueReportsFullPath()
    {
        var root = Sample();
        root["objects"]![0]!["properties"]![0]!["value"] = "5";
        var error = Assert.Throws<JsonException>(() => XylExperimentJson.Deserialize(root.ToJsonString()));
        Assert.Equal("$.objects[0].properties[0].value", error.Path);
    }

    [Fact]
    public void MissingBindingIdIsRejected()
    {
        var root = Sample();
        root["bindings"]![0]!.AsObject().Remove("propertyId");
        var error = Assert.Throws<JsonException>(() => XylExperimentJson.Deserialize(root.ToJsonString()));
        Assert.Equal("$.bindings[0].propertyId", error.Path);
    }

    [Fact]
    public void DuplicateObjectIdUsesExistingContainerValidation()
    {
        var root = Sample();
        var objects = root["objects"]!.AsArray();
        objects.Add(objects[0]!.DeepClone());
        Assert.Throws<InvalidOperationException>(() => XylExperimentJson.Deserialize(root.ToJsonString()));
    }

    [Fact]
    public void DuplicateRootFieldIsRejected()
    {
        string json = Sample().ToJsonString();
        json = "{\"version\":\"0.1.0\"," + json[1..];
        var error = Assert.Throws<JsonException>(() => XylExperimentJson.Deserialize(json));
        Assert.Equal("$.version", error.Path);
    }
}