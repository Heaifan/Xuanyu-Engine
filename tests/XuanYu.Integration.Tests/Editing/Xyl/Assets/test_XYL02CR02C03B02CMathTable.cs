using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B02CMathTable
{
    [Fact]
    public void TableEditsKeepMetadataAndFormulaDependencies()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var session = new XylMathEditSession();
        Assert.True(session.ApplyTable("试验", "描述", [new("x", "3", "m", "距离")],
            [new("b", "a+4", "m"), new("a", "x*2", "m")], ["b"]));
        var parsed = XylMathModelJson.Deserialize(session.Source);
        Assert.Equal("m", parsed.Inputs[0].Unit); Assert.Equal("距离", parsed.Inputs[0].Description);
        Assert.Equal("m", parsed.Formulas[0].Unit); Assert.Equal("描述", parsed.Description);
        Assert.Equal(10d, session.Evaluate(context.Resources!).Values["b"].AsNumber());
        Assert.True(session.Undo()); Assert.Empty(session.Definition.Inputs);
        Assert.True(session.Redo()); Assert.Equal(10d, session.Evaluate(context.Resources!).Values["b"].AsNumber());
    }
    [Fact]
    public void InvalidTableValueDoesNotReplaceValidSource()
    {
        var session = new XylMathEditSession();
        session.ApplyTable("模型", "", [new("x", "3")], [new("y", "x*2")], ["y"]);
        string before = session.Source;
        Assert.Throws<FormatException>(() => session.ApplyTable("模型", "", [new("x", "-")], [new("y", "x*2")], ["y"]));
        Assert.Equal(before, session.Source);
    }
    [Fact]
    public void TableChangesPreserveReferenceMapAndBooleanType()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var model = new XylMathModelDefinition("Double", [new("x", XylValue.FromNumber(3))],
            [new("y", "x*2")], ["y"], new Dictionary<string, Guid>());
        string path = resources.CreateXylMathModel("Double", model); Guid id = resources.ReadIdentity(path)!.Value;
        var session = new XylMathEditSession();
        session.ApplyDefinition(model with { References = new Dictionary<string, Guid> { ["Double"] = id } });
        session.ApplyTable("Caller", "", [new("x", "3")], [new("ok", "Double(x)>5", IsBooleanOutput: true)], ["ok"]);
        Assert.Equal(id, session.Definition.References["Double"]);
        Assert.True(session.Evaluate(resources).Values["ok"].AsBoolean());
        string saved = session.Save(resources, "Caller");
        Assert.True(resources.OpenXylModel(saved).Model.Evaluate()["ok"].AsBoolean());
    }
    [Fact]
    public void FormulaPreviewRecognizesDeclaredModelCallsOnly()
    {
        Assert.NotNull(XylMathPreview.Parse("Double(x)+sqrt(x)", new HashSet<string> { "Double" }));
        Assert.Throws<XylException>(() => XylMathPreview.Parse("Double(x)"));
        Assert.Throws<XylException>(() => XylMathPreview.Parse("sqrt(x,2)", new HashSet<string> { "Double" }));
    }
}