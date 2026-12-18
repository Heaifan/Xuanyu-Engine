using System.Text.Json;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed partial class test_XYL02CR02C03B02AUnifiedJson
{
    [Theory]
    [InlineData("{\"name\":\"M\",\"inputs\":{\"x\":3,\"x\":4},\"formulas\":{},\"outputs\":[]}", "$.inputs.x")]
    [InlineData("{\"name\":\"M\",\"inputs\":{\"x\":3},\"formulas\":{\"x\":\"2\"},\"outputs\":[]}", "$.formulas.x")]
    [InlineData("{\"name\":\"M\",\"inputs\":{\"x\":null},\"formulas\":{},\"outputs\":[]}", "$.inputs.x")]
    [InlineData("{\"name\":\"M\",\"inputs\":{},\"formulas\":{\"y\":\"\"},\"outputs\":[]}", "$.formulas.y")]
    [InlineData("{\"name\":\"M\",\"inputs\":{},\"formulas\":{},\"outputs\":[\"y\"]}", "$.outputs[0]")]
    [InlineData("{\"name\":\"M\",\"inputs\":{\"x\":1},\"formulas\":{},\"outputs\":[\"x\",\"x\"]}", "$.outputs[1]")]
    [InlineData("{\"name\":\"M\",\"inputs\":{},\"formulas\":{},\"outputs\":[],\"references\":{\"Double\":\"00000000-0000-0000-0000-000000000000\"}}", "$.references.Double")]
    [InlineData("{\"name\":\"M\",\"inputs\":{},\"formulas\":{},\"outputs\":[],\"steps\":[]}", "$.steps")]
    [InlineData("{\"name\":\"M\",\"inputs\":{},\"formulas\":{\"y\":{\"expression\":\"2\",\"type\":\"int\"}},\"outputs\":[]}", "$.formulas.y.type")]
    public void InvalidDeclarationHasPreciseDiagnostic(string source, string path)
    {
        Assert.Equal(path, Assert.Throws<JsonException>(() => XylMathModelJson.Deserialize(source)).Path);
    }
}