using System.Text.Json;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed partial class test_XYL02CR02C03B02AUnifiedJson
{
    [Fact]
    public void MinimalModelRoundTripsWithoutAssemblyFields()
    {
        const string source = """
            {"name":"Double","inputs":{"x":3},"formulas":{"y":"x * 2"},"outputs":["y"]}
            """;
        var model = XylMathModelJson.Deserialize(source);
        Assert.Equal("Double", model.Name);
        Assert.Equal(3d, Assert.Single(model.Inputs).DefaultValue.AsNumber());
        Assert.Equal("x * 2", Assert.Single(model.Formulas).Expression);
        Assert.Equal("y", Assert.Single(model.Outputs));
        Assert.Empty(model.References);
        string json = XylMathModelJson.Serialize(model);
        using var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;
        Assert.Equal(4, root.EnumerateObject().Count());
        Assert.Equal(3d, root.GetProperty("inputs").GetProperty("x").GetDouble());
        Assert.Equal("x * 2", root.GetProperty("formulas").GetProperty("y").GetString());
        Assert.Equal(json, XylMathModelJson.Serialize(XylMathModelJson.Deserialize(json)));
    }

    [Fact]
    public void MetadataAndBooleanValuesRemainAvailable()
    {
        var model = XylMathModelJson.Deserialize("""
            {"name":"运动","description":"试验","inputs":{"x":{"value":3,"unit":"m","description":"初始值"},"enabled":true},
             "formulas":{"y":{"expression":"x * 2","unit":"m"},"ok":{"expression":"enabled","type":"boolean"}},"outputs":["y","ok"]}
            """);
        Assert.Equal("m", model.Inputs[0].Unit);
        Assert.Equal("初始值", model.Inputs[0].Description);
        Assert.True(model.Inputs[1].DefaultValue.AsBoolean());
        Assert.True(model.Formulas[1].IsBoolean);
        Assert.Equal("m", model.Formulas[0].Unit);
        string json = XylMathModelJson.Serialize(model);
        Assert.Equal(json, XylMathModelJson.Serialize(XylMathModelJson.Deserialize(json)));
    }

    [Fact]
    public void ReferenceAliasesAndFormulaDependenciesRoundTripAsDeclarations()
    {
        var id = Guid.NewGuid();
        var model = XylMathModelJson.Deserialize($$$"""
            {"name":"组合计算","inputs":{"x":3},"formulas":{"a":"Double(x)","b":"Double(a)","c":"a + b"},
             "outputs":["c"],"references":{"Double":"{{{id:D}}}"}}
            """);
        Assert.Equal(id, model.References["Double"]);
        Assert.Equal(new[] { "Double(x)", "Double(a)", "a + b" }, model.Formulas.Select(f => f.Expression));
        string json = XylMathModelJson.Serialize(model);
        Assert.Equal(json, XylMathModelJson.Serialize(XylMathModelJson.Deserialize(json)));
    }

    [Fact]
    public void EmptyDraftAndDirectInputOutputAreRepresentable()
    {
        var blank = XylMathModelJson.Deserialize("""{"name":"草稿","inputs":{},"formulas":{},"outputs":[]}""");
        Assert.Empty(blank.Formulas);
        Assert.Empty(blank.Outputs);
        var direct = XylMathModelJson.Deserialize("""{"name":"直通","inputs":{"x":3},"formulas":{},"outputs":["x"]}""");
        Assert.Equal("x", Assert.Single(direct.Outputs));
    }
}