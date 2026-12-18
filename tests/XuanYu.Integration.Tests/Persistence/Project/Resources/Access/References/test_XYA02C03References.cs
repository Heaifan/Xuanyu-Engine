using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02C03References
{
    [Fact]
    public void ActualSvgXysAndSceneReferencesResolveAfterRename()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        var scene = new PreviewScene(temp.Root); var library = scene.ManagedAssetLibrary;
        library.EnsureTypedRoots();
        string elements = library.CreateFolder(VectorAssetLibrary.Elements, "Test");
        string composites = library.CreateFolder(VectorAssetLibrary.Composites, "Test");
        var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string part = library.SaveTyped(elements, "Part", shape); Guid id = library.GetOrCreateId(part);
        var composite = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        composite.AddReference(library, id); string symbol = library.SaveTyped(composites, "Symbol", composite);
        string xys = Path.Combine(temp.Root, "entities.json");
        XysPackage.Parse($$$"""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[
            {"id":"tpl.item","name":"物件","components":[],"representation":{"asset":"{{{id:D}}}","sizeMode":"pixels","size":32}}]}
            """).Save(xys);
        var entity = scene.CreateLogicEntity(); scene.BindSymbol(entity.Id, part);
        string saved = Path.Combine(temp.Root, "world.xyscene"); SceneFile.Save(scene, saved);
        resources.RefreshCatalog(); var report = resources.ReferenceReport;
        Assert.Empty(report.Issues);
        Assert.Equal(3, report.References.Count(r => r.TargetId == id && r.TargetPath == part));
        Assert.Contains(report.References, r => r.SourcePath == symbol);
        Assert.Contains(report.References, r => r.SourcePath == xys);
        Assert.Contains(report.References, r => r.SourcePath == saved);
        Assert.Throws<InvalidOperationException>(() => resources.Delete(part));
        string moved = resources.Rename(part, "Renamed.svg"); resources.RefreshCatalog();
        Assert.Equal(id, resources.ReadIdentity(moved));
        Assert.Equal(3, resources.ReferenceReport.References.Count(r => r.TargetPath == moved));
        Assert.Equal(moved, resources.ReferenceReport.Find(id));
        Assert.Empty(resources.ReferenceReport.Issues);
        var restored = new PreviewScene(temp.Root); SceneFile.Load(restored, saved);
        Assert.Equal(moved, restored.GetSymbolAsset(entity.Id)!.SourcePath);
        resources.DeleteMany([moved, symbol, xys, saved]);
        Assert.False(File.Exists(moved)); Assert.False(File.Exists(saved));
    }

    [Fact]
    public void OrdinaryJsonGuidIsNotAReferenceAndMissingTargetIsReported()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string item = resources.CreateFile(temp.Root, "item.svg"); Guid id = resources.ReadIdentity(item)!.Value;
        string json = resources.CreateFile(temp.Root, "ordinary.json");
        File.WriteAllText(json, $$"""{"asset":"{{id:D}}"}""");
        var missing = Guid.NewGuid(); string file = resources.CreateFile(temp.Root, "missing.json");
        XysPackage.Parse($$$"""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[
            {"id":"tpl.item","name":"物件","components":[],"representation":{"asset":"{{{missing:D}}}","sizeMode":"pixels","size":32}}]}
            """).Save(file);
        resources.RefreshCatalog(); var report = resources.ReferenceReport;
        Assert.Contains(report.Issues, i => i.Kind == ProjectReferenceIssueKind.Missing && i.Path == file);
        Assert.DoesNotContain(report.References, r => r.SourcePath == json);
        Assert.Contains(item, report.Unreferenced);
        resources.Delete(item); Assert.False(File.Exists(item));
    }
}