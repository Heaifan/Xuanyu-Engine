using System.Text.Json.Nodes;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02C03Protection
{
    [Fact]
    public void FreshDeletionScanProtectsNewReferencesAndBatchPreflight()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        var scene = new PreviewScene(temp.Root); var library = scene.ManagedAssetLibrary;
        string folder = library.CreateFolder("", "Test"); var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string item = library.Save(folder, "Item", shape); resources.RefreshCatalog();
        string independent = resources.CreateFile(temp.Root, "ordinary.json");
        var entity = scene.CreateLogicEntity(); scene.BindSymbol(entity.Id, item);
        string saved = Path.Combine(temp.Root, "world.xyscene"); SceneFile.Save(scene, saved);
        Assert.Throws<InvalidOperationException>(() => resources.DeleteMany([independent, Path.GetDirectoryName(item)!]));
        Assert.True(File.Exists(independent)); Assert.True(File.Exists(item));
        resources.RefreshCatalog(); resources.DeleteMany([independent, item, saved]);
        Assert.False(File.Exists(item)); Assert.False(File.Exists(independent));
    }

    [Fact]
    public void LegacyScenePathBlocksTargetMoveAndDelete()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        var scene = new PreviewScene(temp.Root); var library = scene.ManagedAssetLibrary;
        string folder = library.CreateFolder("", "Test"); var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string item = library.Save(folder, "Item", shape);
        var entity = scene.CreateLogicEntity(); scene.BindSymbol(entity.Id, item);
        string saved = Path.Combine(temp.Root, "world.xyscene"); SceneFile.Save(scene, saved);
        var json = JsonNode.Parse(File.ReadAllText(saved))!;
        var representation = json["Entities"]!.AsArray().Select(e => e?["Representation"]).OfType<JsonObject>().Single();
        Assert.True(representation.Remove("AssetGuid")); File.WriteAllText(saved, json.ToJsonString());
        resources.RefreshCatalog();
        Assert.Contains(resources.ReferenceReport.References, r => r.LegacyPath && r.TargetPath == item);
        Assert.Throws<InvalidOperationException>(() => resources.Rename(item, "After.svg"));
        Assert.Throws<InvalidOperationException>(() => resources.Delete(item)); Assert.True(File.Exists(item));
    }

    [Fact]
    public void DuplicateIdentityAndUnreadableSourceDoNotAllowUnsafeDeletion()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string a = resources.CreateFile(temp.Root, "A.svg"), b = resources.CreateFile(temp.Root, "B.svg");
        File.WriteAllText(b + ".asset-id", File.ReadAllText(a + ".asset-id"));
        resources.RefreshCatalog();
        Assert.Equal(2, resources.ReferenceReport.Issues.Count(i => i.Kind == ProjectReferenceIssueKind.Identity));
        Assert.Throws<InvalidDataException>(() => resources.ReferenceReport.Find(resources.ReadIdentity(a)!.Value));
        Assert.Throws<InvalidOperationException>(() => resources.Delete(a));
        string broken = resources.CreateFile(temp.Root, "Broken.json"); File.WriteAllText(broken, "{");
        string valid = resources.CreateFile(temp.Root, "Valid.json");
        Assert.Throws<InvalidOperationException>(() => resources.Delete(valid)); Assert.True(File.Exists(valid));
        resources.Delete(broken); Assert.False(File.Exists(broken));
        resources.Delete(valid); Assert.False(File.Exists(valid));
    }
}