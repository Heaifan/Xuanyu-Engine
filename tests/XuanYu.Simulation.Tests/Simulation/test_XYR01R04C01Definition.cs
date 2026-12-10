using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R04C01Definition
{
    [Fact]
    public void Json_RoundTripPreservesTypedInputs()
    {
        const string json = """{"id":"疲劳","inputs":{"rate":2.5,"enabled":true}}""";
        var definition = XyrMechanismJson.Deserialize(json);
        var restored = XyrMechanismJson.Deserialize(XyrMechanismJson.Serialize(definition));
        Assert.Equal("疲劳", restored.Id);
        Assert.Equal(2.5, restored.Inputs["rate"].AsNumber());
        Assert.True(restored.Inputs["enabled"].AsBoolean());
        Assert.Equal(2, restored.Inputs.Count);
        Assert.Empty(XyrMechanismJson.Deserialize("""{"id":"空输入"}""").Inputs);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"inputs\":{}}")]
    [InlineData("{\"id\":1}")]
    [InlineData("{\"id\":\"机制\",\"inputs\":[]}")]
    [InlineData("{\"id\":\"机制\",\"inputs\":{\"x\":\"1\"}}")]
    [InlineData("{\"id\":\"机制\",\"inputs\":{\"x\":null}}")]
    public void Json_RejectsInvalidShape(string json) =>
        Assert.Throws<JsonException>(() => XyrMechanismJson.Deserialize(json));

    [Fact]
    public void Definition_RejectsBlankNamesAndNonFiniteNumbers()
    {
        Assert.Throws<ArgumentException>(() => new XyrMechanismDefinition(" "));
        Assert.Throws<ArgumentException>(() => new XyrMechanismDefinition("机制",
            new Dictionary<string, XylValue> { [" "] = XylValue.FromNumber(1) }));
        Assert.Throws<XylException>(() => XylValue.FromNumber(double.PositiveInfinity));
    }

    [Fact]
    public void InputAndOutputMaps_AreSnapshots()
    {
        var values = new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(1) };
        var definition = new XyrMechanismDefinition("机制", values);
        var result = new XyrMechanismResult(values);
        values["x"] = XylValue.FromNumber(2);
        Assert.Equal(1d, definition.Inputs["x"].AsNumber());
        Assert.Equal(1d, result.Outputs["x"].AsNumber());
        Assert.Empty(XyrMechanismResult.Empty.Outputs);
    }
}