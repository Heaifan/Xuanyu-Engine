using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B02CMathFormulaVariables
{
    [Fact]
    public void IntermediateValuesAreAvailableWithoutPublicOutputs()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var session = new XylMathEditSession();
        session.ApplyTable("模型", "", [new("x", "3", "m")], [new("a", "x*2", "m"), new("b", "0")], []);
        string before = session.Source;
        var values = session.FormulaVariables(context.Resources!, "b");
        Assert.Equal(XylValue.FromNumber(3), values["x"]!.Value);
        Assert.Equal(XylValue.FromNumber(6), values["a"]!.Value);
        Assert.DoesNotContain("b", values.Keys);
        Assert.Empty(session.Definition.Outputs); Assert.Equal(before, session.Source);
        Assert.True(session.Undo()); Assert.Empty(session.Definition.Formulas);
    }

    [Fact]
    public void UnresolvedSymbolsRemainAvailableWithoutInventingValues()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var session = new XylMathEditSession();
        session.ApplyTable("模型", "", [new("x", "3")], [new("a", "missing*2"), new("b", "0")], []);
        var values = session.FormulaVariables(context.Resources!, "b");
        Assert.Equal(XylValue.FromNumber(3), values["x"]!.Value);
        Assert.True(values.ContainsKey("a")); Assert.Null(values["a"]);
        Assert.DoesNotContain("b", values.Keys); Assert.Empty(session.Definition.Outputs);
    }
}