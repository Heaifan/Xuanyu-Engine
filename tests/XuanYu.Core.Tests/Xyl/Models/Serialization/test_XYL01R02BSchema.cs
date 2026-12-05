using System.Text.Json;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02BSchema
{
    private const string Prefix = """{"version":"0.1.0","name":"模型","parameters": """;
    private const string Output = """{"name":"y","type":"float64","expression":"1"}""";

    [Theory]
    [InlineData("{")]
    [InlineData("not json")]
    [InlineData("{\"version\":\"0.1.0\",}")]
    public void InvalidJsonSyntax(string json) =>
        Assert.ThrowsAny<JsonException>(() => XylModelJson.Deserialize(json));

    [Theory]
    [InlineData("[]", "$")]
    [InlineData("null", "$")]
    [InlineData("{}", "$.version")]
    [InlineData("""{"version":1}""", "$.version")]
    [InlineData("""{"version":"2.0.0"}""", "$.version")]
    [InlineData("""{"version":"0.1.0","Name":"模型"}""", "$.Name")]
    [InlineData("""{"version":"0.1.0","version":"0.1.0"}""", "$.version")]
    [InlineData("""{"version":"0.1.0"}""", "$.name")]
    [InlineData("""{"version":"0.1.0","name":"模型"}""", "$.parameters")]
    [InlineData("""{"version":"0.1.0","name":"模型","parameters":[]}""", "$.outputs")]
    [InlineData("""{"version":"0.1.0","name":"模型","parameters":{},"outputs":[]}""", "$.parameters")]
    [InlineData("""{"version":"0.1.0","name":"模型","parameters":[],"outputs":null}""", "$.outputs")]
    public void InvalidRootSchema(string json, string path) => AssertPath(json, path);

    [Theory]
    [InlineData("null", "$.parameters[0]")]
    [InlineData("{}", "$.parameters[0].name")]
    [InlineData("""{"name":"x"}""", "$.parameters[0].defaultValue")]
    [InlineData("""{"name":"x","defaultValue":"2"}""", "$.parameters[0].defaultValue")]
    [InlineData("""{"name":"x","defaultValue":null}""", "$.parameters[0].defaultValue")]
    [InlineData("""{"name":"x","defaultValue":1e999}""", "$.parameters[0].defaultValue")]
    [InlineData("""{"name":"x","defaultValue":2,"unit":null}""", "$.parameters[0].unit")]
    public void InvalidParameterSchema(string parameter, string path) =>
        AssertPath(Prefix + "[" + parameter + "],\"outputs\":[" + Output + "]}", path);

    [Theory]
    [InlineData("null", "$.outputs[0]")]
    [InlineData("""{"name":"y","expression":"1"}""", "$.outputs[0].type")]
    [InlineData("""{"name":"y","type":"number","expression":"1"}""", "$.outputs[0].type")]
    [InlineData("""{"name":"y","type":"Float64","expression":"1"}""", "$.outputs[0].type")]
    [InlineData("""{"name":"y","type":"float64"}""", "$.outputs[0].expression")]
    [InlineData("""{"name":"y","type":"float64","expression":1}""", "$.outputs[0].expression")]
    [InlineData("""{"name":"y","type":"float64","expression":"1","extra":0}""", "$.outputs[0].extra")]
    public void InvalidOutputSchema(string output, string path) =>
        AssertPath(Prefix + "[],\"outputs\":[" + output + "]}", path);

    private static void AssertPath(string json, string path)
    {
        var error = Assert.Throws<JsonException>(() => XylModelJson.Deserialize(json));
        Assert.Equal(path, error.Path);
    }
}