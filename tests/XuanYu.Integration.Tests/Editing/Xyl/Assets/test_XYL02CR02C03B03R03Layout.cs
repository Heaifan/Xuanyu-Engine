using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B03R03Layout
{
    private static XylMathModelDefinition Model() => XylMathModelJson.Deserialize("""
        {"name":"Layout","inputs":{"x":3},"formulas":{"a":"x*2"},"outputs":["a"]}
        """);
    private static XylMathLayoutState Layout(double x) => new(true,
        [new(XylMathNodeKind.Input, "x", x, 25), new(XylMathNodeKind.Formula, "a", 240, 60),
         new(XylMathNodeKind.Output, "a", 480, 60)]);

    [Fact]
    public void SavedLayoutSurvivesReopenRenameAndModelJsonIsUnchanged()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Layout");
        var resources = context.Resources!; var path = resources.CreateXylMathModel("Layout", Model());
        Guid id = resources.ReadIdentity(path)!.Value; string before = File.ReadAllText(path);
        Guid scene = Guid.NewGuid(); context.SetActiveScene(scene); context.SetXylWorkspace(new([], [], null, null));
        var layout = Layout(32); XylMathLayoutStore.Save(context, id, layout);
        Assert.Equal(before, File.ReadAllText(path));
        string renamed = resources.Rename(path, "Renamed"); context.Close(); context.Open(temp.Root);
        var restored = XylMathLayoutStore.Read(context, id)!;
        Assert.True(restored.ShowGraph); Assert.Equal(layout.Nodes, restored.Nodes);
        Assert.Equal(scene, context.Current!.Manifest.ActiveSceneId);
        Assert.Equal(id, context.Resources!.ReadIdentity(renamed));
        Assert.Equal(6d, context.Resources!.CompileXylMathModel(Model(), id).Evaluate()["a"].AsNumber());
    }
    [Fact]
    public void CopiesHaveIndependentLayoutsAndProjectsAreIsolated()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First");
        context.SetXylWorkspace(new([], [], null, null)); var session = new XylMathEditSession();
        session.ApplyDefinition(Model()); session.Save(context.Resources!, "Original"); Guid original = session.AssetId!.Value;
        XylMathLayoutStore.Save(context, original, Layout(10)); session.Save(context.Resources!, "Copy"); Guid copy = session.AssetId!.Value;
        Assert.NotEqual(original, copy); XylMathLayoutStore.Save(context, copy, Layout(80));
        context.Close(); context.Create(second.Root, "Second"); Assert.Null(XylMathLayoutStore.Read(context, original));
        context.Close(); context.Open(first.Root);
        Assert.Equal(10d, XylMathLayoutStore.Read(context, original)!.Nodes[0].X);
        Assert.Equal(80d, XylMathLayoutStore.Read(context, copy)!.Nodes[0].X);
    }
    [Fact]
    public void MatchFiltersStaleAndInvalidPositionsAndKeepsSameNameOutputSeparate()
    {
        var positions = Layout(20).Nodes.Concat(new XylMathNodePosition[]
        {
            new(XylMathNodeKind.Input, "removed", 5, 5), new(XylMathNodeKind.Input, "x", 90, 90),
            new(XylMathNodeKind.Formula, "a", double.NaN, 5)
        });
        var matched = XylMathLayoutStore.Match(XylMathGraph.Build(Model()), positions);
        Assert.Equal(3, matched.Length); Assert.Equal(20d, matched[0].X);
        Assert.Equal(2, matched.Count(p => p.Name == "a"));
        Assert.Equal(480d, matched.Single(p => p.Kind == XylMathNodeKind.Output).X);
    }
    [Fact]
    public void LayoutUpdatePreservesObjectWorkspaceState()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "State");
        Guid obj = Guid.NewGuid(), property = Guid.NewGuid(), model = Guid.NewGuid();
        context.SetXylWorkspace(new([obj], [obj], obj, property, 2, 260, 360));
        XylMathLayoutStore.Save(context, model, Layout(12)); context.Close(); context.Open(temp.Root);
        var state = context.Current!.Manifest.XylWorkspace!;
        Assert.Equal(obj, Assert.Single(state.Loaded)); Assert.Equal(obj, state.Selected); Assert.Equal(property, state.Property);
        Assert.Equal(2, state.ViewMode); Assert.Equal(260d, state.LeftWidth); Assert.NotNull(XylMathLayoutStore.Read(context, model));
    }
}