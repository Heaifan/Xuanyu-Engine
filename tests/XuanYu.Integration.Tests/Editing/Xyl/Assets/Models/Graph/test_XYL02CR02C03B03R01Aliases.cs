using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B03R01Aliases
{
    [Fact]
    public void PreferredAliasAvoidsConflictsAndReservedFunctions()
    {
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"Double","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}
            """));
        Guid first = Guid.NewGuid(), second = Guid.NewGuid(), third = Guid.NewGuid();
        var definition = XylMathReferenceInsertion.Add(XylMathEditSession.Blank(), first, model, "Double");
        definition = XylMathReferenceInsertion.Add(definition, second, model, "Double");
        definition = XylMathReferenceInsertion.Add(definition, third, model, "sqrt");
        Assert.Equal(first, definition.References["Double"]);
        Assert.Equal(second, definition.References["Double_2"]);
        Assert.Equal(third, definition.References["Model1"]);
        definition = XylMathReferenceInsertion.Add(definition, first, model, "RenamedFile");
        Assert.Equal(3, definition.References.Count);
        Assert.Equal("Double()", definition.Formulas[^1].Expression);
        definition = XylMathReferenceInsertion.Add(definition, Guid.NewGuid(), model, "bad name");
        Assert.Contains("Model2", definition.References.Keys);
        var result = XylCompiledMathModel.Compile(definition with { Outputs = ["r1", "r2", "r3", "r4", "r5"] }, _ => model).Evaluate();
        Assert.All(result.Values, value => Assert.Equal(6d, value.AsNumber()));
    }
}