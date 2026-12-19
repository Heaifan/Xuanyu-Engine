using System.Text.Json;
using Xunit;
using XuanYu.World.Xys;

namespace XuanYu.Ecs.Tests;

public sealed class test_XYS030AssetDocument
{
    [Theory]
    [InlineData("valueType", "type.faction", "\"kind\":\"enum\",\"members\":[]")]
    [InlineData("property", "property.health", "\"type\":\"Int32\",\"default\":100")]
    [InlineData("component", "cmp.health", "\"properties\":[{\"ref\":\"11111111-1111-4111-8111-111111111111\"}]")]
    [InlineData("template", "tpl.player", "\"components\":[]")]
    public void RoundTrip(string kind, string id, string fields)
    {
        var asset = XysAssetDocument.Parse(Source(kind, id, fields));
        var restored = XysAssetDocument.Parse(asset.ToJson());
        Assert.Equal(kind, restored.Kind);
        Assert.Equal(id, restored.Id);
        Assert.True(JsonElement.DeepEquals(asset.Definition, restored.Definition));
    }

    [Theory]
    [InlineData("unknown", "property.health")]
    [InlineData("component", "property.health")]
    public void RejectsInvalidIdentity(string kind, string id) =>
        Assert.Throws<InvalidDataException>(() => XysAssetDocument.Parse(Source(kind, id, "\"default\":0")));

    [Fact]
    public void RejectsLegacyPackageAndMalformedJson()
    {
        Assert.Throws<InvalidDataException>(() => XysAssetDocument.Parse("{"));
        Assert.Throws<InvalidDataException>(() => XysAssetDocument.Parse(
            """{"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[]}"""));
    }

    private static string Source(string kind, string id, string fields) =>
        $$"""{"format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"测试",{{fields}} } }""";
}