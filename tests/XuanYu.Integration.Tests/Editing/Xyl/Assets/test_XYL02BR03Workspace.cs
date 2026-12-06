using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR03Workspace
{
    [Fact]
    public void ReopenRestoresTwoAssetsAndManifestStateAfterRenameMove()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Workspace"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid a = doc.AddObject(), b = doc.AddObject(); Guid p = doc.AddProperty(b);
        doc.SetValue(b, p, "17"); string pathA = assets.Save(a); string pathB = assets.Save(b);
        Guid assetA = assets.AssetId(a)!.Value, assetB = assets.AssetId(b)!.Value;
        var state = new XylWorkspaceState([assetA, assetB], [assetB], assetB, p, 2, 255, 360);
        context.SetXylWorkspace(state);
        string renamed = resources.Rename(pathB, "Renamed");
        resources.Move(renamed, resources.CreateDirectory(temp.Root, "Moved"));
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        var restored = context.Current!.Manifest.XylWorkspace!;
        Assert.Equal(state.Loaded, restored.Loaded); Assert.Equal(state.Expanded, restored.Expanded);
        Assert.Equal(assetB, restored.Selected); Assert.Equal(p, restored.Property);
        Assert.Equal(2, restored.ViewMode); Assert.Equal(255d, restored.LeftWidth); Assert.Equal(360d, restored.RightWidth);
        var reopened = new XylObjectEditDocument(); var links = new XylObjectAssets(resources, reopened);
        Assert.Empty(XylWorkspaceRestore.Restore(resources, links, restored));
        Assert.Equal(2, reopened.Objects.Count); Assert.Equal("Renamed", reopened.Get(b).Name);
        Assert.Equal(17d, reopened.GetProperty(b, p).Value.AsNumber());
        Assert.Equal(assetA, links.AssetId(a)); Assert.True(File.Exists(pathA));
    }

    [Fact]
    public void LegacyProjectLoadsAllButExplicitEmptyAndDeletedAssetsAreNotRestored()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Workspace"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(); string path = assets.Save(id); Guid assetId = assets.AssetId(id)!.Value;
        var reopened = new XylObjectEditDocument(); var links = new XylObjectAssets(resources, reopened);
        Assert.Empty(XylWorkspaceRestore.Restore(resources, links, null)); Assert.Single(reopened.Objects);
        links.Unload(id); context.SetXylWorkspace(new([], [], null, null));
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        var empty = new XylObjectEditDocument(); var emptyLinks = new XylObjectAssets(resources, empty);
        Assert.Empty(XylWorkspaceRestore.Restore(resources, emptyLinks, context.Current!.Manifest.XylWorkspace));
        Assert.Empty(empty.Objects); Assert.True(File.Exists(path));
        resources.Delete(path);
        Assert.Single(XylWorkspaceRestore.Restore(resources, emptyLinks, new([assetId], [], null, null)));
        Assert.Empty(empty.Objects);
    }

    [Fact]
    public void WorkspaceStateIsProjectLocalAndDoesNotOverwriteActiveScene()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First");
        Guid scene = Guid.NewGuid(), asset = Guid.NewGuid();
        context.SetActiveScene(scene); context.SetXylWorkspace(new([asset], [], asset, null));
        context.Close(); context.Create(second.Root, "Second");
        Assert.Null(context.Current!.Manifest.XylWorkspace);
        context.SetXylWorkspace(new([], [], null, null)); context.Close(); context.Open(first.Root);
        Assert.Equal(scene, context.Current!.Manifest.ActiveSceneId);
        Assert.Equal(asset, Assert.Single(context.Current.Manifest.XylWorkspace!.Loaded));
    }
}