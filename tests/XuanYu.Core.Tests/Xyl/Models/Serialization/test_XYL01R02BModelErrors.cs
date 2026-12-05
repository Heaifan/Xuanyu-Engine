using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02BModelErrors
{
    [Fact]
    public void DuplicateParameterUsesModelValidation()
    {
        Assert.Throws<XylModelException>(() => XylModelJson.Deserialize("""
            {"version":"0.1.0","name":"模型","parameters":[{"name":"x","defaultValue":1},
             {"name":"x","defaultValue":2}],"outputs":[{"name":"y","type":"float64","expression":"x"}]}
            """));
    }

    [Fact]
    public void EmptyOutputsUseModelValidation()
    {
        Assert.Throws<XylModelException>(() => XylModelJson.Deserialize("""
            {"version":"0.1.0","name":"模型","parameters":[],"outputs":[]}
            """));
    }

    [Fact]
    public void FormulaSyntaxErrorRetainsLocation()
    {
        var error = Assert.Throws<XylModelException>(() => XylModelJson.Deserialize("""
            {"version":"0.1.0","name":"模型","parameters":[],
             "outputs":[{"name":"y","type":"float64","expression":"1 + @"}]}
            """));
        Assert.Equal("y", error.OutputName);
        Assert.Equal(4, Assert.IsType<XylException>(error.FormulaError).Position);
    }

    [Fact]
    public void DeserializationDoesNotEvaluateDefaultValues()
    {
        var model = XylModelJson.Deserialize("""
            {"version":"0.1.0","name":"模型","parameters":[{"name":"x","defaultValue":0}],
             "outputs":[{"name":"y","type":"float64","expression":"1/x"}]}
            """);
        var error = Assert.Throws<XylModelException>(() => model.Evaluate());
        Assert.Equal("y", error.OutputName);
        Assert.Equal(1, Assert.IsType<XylException>(error.FormulaError).Position);
        var result = model.Evaluate(new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(2) });
        Assert.Equal(0.5d, result["y"].AsNumber());
    }
}