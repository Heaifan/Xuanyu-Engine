using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02CR02C03B02A
{
    [Fact]
    public void FreeFormulaCreatesNoSeparateAssetAndReopens()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylCompositeEditSession();
        Guid formula = session.AddFormula(resources, "自由公式", new("y", "x*2"), [new("x", XylValue.FromNumber(3))]);
        Assert.Empty(resources.XylModelFiles());
        Assert.Throws<XylModelException>(() => session.Save(resources, "Incomplete"));
        Assert.Throws<XylModelException>(() => session.Evaluate(resources));
        session.SetOutput(resources, new("result", new(formula, "y")));
        Assert.Equal(6d, Result(session, resources));
        string path = session.Save(resources, "Free");
        Assert.Single(resources.XylModelFiles());
        var report = resources.InspectReferences();
        Assert.DoesNotContain(report.References, r => r.SourcePath == path);
        Assert.DoesNotContain(report.Issues, i => i.Path == path);
        var reopened = new XylCompositeEditSession(); reopened.Open(resources, path);
        Assert.Equal(session.Source, reopened.Source);
        Assert.Equal(formula, Assert.Single(reopened.Definition.Steps).Id);
        Assert.Equal(6d, Result(reopened, resources));
    }

    [Fact]
    public void MixedFormulaBindingEditingHistoryAndNestedAsset()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylCompositeEditSession();
        string basic = resources.CreateXylModel("Double", new("Double", [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]));
        Guid assetId = resources.ReadIdentity(basic)!.Value; byte[] original = File.ReadAllBytes(basic);
        Guid reference = session.AddStep(resources, assetId, "Double");
        Guid formula = session.AddFormula(resources, "自由公式", new("y", "x*2"), [new("x", XylValue.FromNumber(3))]);
        session.SetOutput(resources, new("result", new(formula, "y")));
        session.SetBinding(resources, formula, "x", new(reference, "y"));
        Assert.Equal(12d, Result(session, resources));
        session.SetBinding(resources, formula, "x", null);
        Assert.Equal(6d, Result(session, resources));
        Assert.True(session.Undo()); Assert.Equal(12d, Result(session, resources));
        session.SetFormula(resources, formula, new("y", "x*3"));
        Assert.Equal(18d, Result(session, resources));
        Assert.True(session.Undo()); Assert.Equal(12d, Result(session, resources));
        Assert.True(session.Redo()); Assert.Equal(18d, Result(session, resources));
        string inner = session.Save(resources, "Mixed");
        Assert.Equal(original, File.ReadAllBytes(basic));
        var report = resources.InspectReferences();
        var link = Assert.Single(report.References, r => r.SourcePath == inner);
        Assert.Equal(assetId, link.TargetId);
        Assert.DoesNotContain(report.Issues, i => i.Path == inner);
        Assert.Throws<InvalidOperationException>(() => resources.Delete(basic));
        var outer = new XylCompositeEditSession();
        Guid nested = outer.AddStep(resources, session.AssetId!.Value, "Mixed");
        outer.SetOutput(resources, new("result", new(nested, "result")));
        Assert.Equal(18d, Result(outer, resources));
        var trace = outer.Evaluate(resources);
        Assert.True(Assert.Single(trace.Steps).CompositeTrace!.Steps.Single(s => s.StepId == formula).IsInlineFormula);
    }

    private static double Result(XylCompositeEditSession session, ProjectResources resources) =>
        session.Evaluate(resources).Values["result"].AsNumber();
}