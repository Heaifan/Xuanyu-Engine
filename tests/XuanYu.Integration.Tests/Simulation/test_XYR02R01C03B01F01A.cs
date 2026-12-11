using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02R01C03B01F01A
{
    [Fact]
    public void SavedWorkflowMovesReopensAndExecutesWithOriginalIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var registry = XyrWorkflowRegistry.CreateDefault(); var draft = new XyrWorkflowDraft();
        var set = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "8" });
        var branch = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("if"));
        draft.SetArguments(branch.Id, new Dictionary<string, string> { ["condition"] = "x > 5" });
        var yes = draft.Insert(new(branch.Id, false, 0), registry.Get("output"));
        draft.SetDetails(yes.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "x*2" }, "成立");
        var no = draft.Insert(new(branch.Id, true, 0), registry.Get("output"));
        draft.SetArguments(no.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "x+1" });

        string path = resources.CreateXyrWorkflow("跳跃", draft.Steps);
        Guid id = resources.ReadIdentity(path)!.Value;
        string moved = resources.Move(path, resources.CreateDirectory(temp.Root, "Other"), "移动");
        Assert.Contains(moved, ProjectWorkspaceScope.VisiblePaths(resources.RefreshCatalog(), ProjectResourceScope.Simulation));
        Assert.Equal(id, resources.ReadIdentity(moved));
        Assert.Throws<ArgumentException>(() => resources.Rename(moved, "wrong.json"));
        string copy = resources.Copy(moved, Path.GetDirectoryName(moved)!, "副本");
        Assert.NotEqual(id, resources.ReadIdentity(copy));
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        var loaded = resources.OpenXyrWorkflow(moved);
        Assert.Equal(id, loaded.AssetId); draft.Load(loaded.Steps);
        Assert.False(draft.CanUndo); Assert.False(draft.CanRedo);
        Assert.Equal("成立", draft.Find(yes.Id).Step.Comment);
        Assert.Equal(no.Id, draft.Find(branch.Id).Step.Else!.Single().Id);
        Assert.Equal(16d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
        draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "2" });
        Assert.Equal(moved, resources.UpdateXyrWorkflow(id, draft.Steps));
        draft.Load(resources.OpenXyrWorkflow(moved).Steps);
        Assert.Equal(3d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
    }

    [Fact]
    public void EmptyAssetAndInvalidEditsDoNotDestroySavedFile()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string path = resources.CreateXyrWorkflow("空机制", []);
        var loaded = resources.OpenXyrWorkflow(path); Assert.Empty(loaded.Steps);
        var draft = new XyrWorkflowDraft();
        var step = draft.Insert(XyrWorkflowSlot.Root(0), XyrWorkflowRegistry.CreateDefault().Get("output"));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "" });
        string before = File.ReadAllText(path);
        Assert.Throws<ArgumentException>(() => resources.UpdateXyrWorkflow(loaded.AssetId, draft.Steps));
        Assert.Equal(before, File.ReadAllText(path));
        resources.Delete(path);
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXyrWorkflow(loaded.AssetId, []));
        Assert.False(File.Exists(path));
    }
}