using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B01
{
    private static Guid Basic(ProjectResources resources) => resources.ReadIdentity(resources.CreateXylModel("Double",
        new("Double", [new("x", XylValue.FromNumber(3))], [new("y", "x*2")])))!.Value;

    [Fact]
    public void DraftAssemblyDisconnectUndoAndSaveRoundTrip()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylCompositeEditSession();
        Guid model = Basic(resources);
        Guid a = session.AddStep(resources, model, "A");
        Guid b = session.AddStep(resources, model, "B");
        Assert.Throws<XylModelException>(() => session.Save(resources, "Incomplete"));
        session.SetBinding(resources, b, "x", new(a, "y"));
        session.SetOutput(resources, new("y", new(b, "y")));
        Assert.Equal(12d, session.Evaluate(resources).Values["y"].AsNumber());
        session.SetBinding(resources, b, "x", null);
        Assert.Equal(6d, session.Evaluate(resources).Values["y"].AsNumber());
        Assert.True(session.Undo()); Assert.Equal(12d, session.Evaluate(resources).Values["y"].AsNumber());
        Assert.True(session.Redo()); Assert.Equal(6d, session.Evaluate(resources).Values["y"].AsNumber());
        string path = session.Save(resources, "Assembly"); Assert.False(session.IsDirty);
        var reopened = new XylCompositeEditSession(); reopened.Open(resources, path);
        Assert.Equal(session.Source, reopened.Source); Assert.Equal(session.AssetId, reopened.AssetId);
    }

    [Fact]
    public void DraftRejectsCyclesAndReferencedRemovalEvenWithoutOutputs()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylCompositeEditSession(); Guid model = Basic(resources);
        Guid a = session.AddStep(resources, model, "A"), b = session.AddStep(resources, model, "B");
        session.SetBinding(resources, b, "x", new(a, "y")); string before = session.Source;
        Assert.Throws<XylModelException>(() => session.SetBinding(resources, a, "x", new(b, "y")));
        Assert.Throws<XylModelException>(() => session.RemoveStep(resources, a));
        Assert.Equal(before, session.Source);
        session.SetBinding(resources, b, "x", null); session.RemoveStep(resources, a);
        Assert.Single(session.Definition.Steps);
    }

    [Fact]
    public void SourceDraftAndNestedAssetsReuseExistingProtocol()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var inner = new XylCompositeEditSession(); Guid model = Basic(resources);
        Guid a = inner.AddStep(resources, model, "A"); inner.SetOutput(resources, new("y", new(a, "y")));
        inner.Save(resources, "Inner"); var outer = new XylCompositeEditSession(); Guid b = outer.AddStep(resources, inner.AssetId!.Value, "Inner");
        outer.SetOutput(resources, new("y", new(b, "y"))); string source = outer.Source;
        var copy = new XylCompositeEditSession(); Assert.True(copy.ApplySource(resources, source));
        Assert.Equal(6d, copy.Evaluate(resources).Values["y"].AsNumber());
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => copy.ApplySource(resources, "{")); Assert.Equal(source, copy.Source);
        copy.Save(resources, "Outer");
        Assert.Throws<XylModelException>(() => copy.AddStep(resources, copy.AssetId!.Value, "Self"));
    }
}