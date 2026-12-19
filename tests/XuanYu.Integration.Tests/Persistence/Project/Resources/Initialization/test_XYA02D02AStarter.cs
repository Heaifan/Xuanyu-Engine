using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using XuanYu.World.Maps;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02AStarter
{
    [Fact]
    public void InitializedProjectContainsRealSceneAndTerrain()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Starter", resources => resources.AppendStarterResources(null));
        string scenePath = Path.Combine(temp.Root, "World", ProjectResources.StarterSceneName);
        string mapPath = Path.Combine(temp.Root, "Terrain", ProjectResources.StarterTerrainName);
        var scene = new PreviewScene(temp.Root); SceneFile.Load(scene, scenePath);
        Assert.Single(scene.Objects); Assert.Equal("Terrain_01", Assert.Single(scene.World.Entities).Name);
        var map = MapFile.Load(mapPath); Assert.Equal(101, map.HeightField.SamplesX);
        Assert.Equal(101, map.HeightField.SamplesY); Assert.Equal(0f, map.HeightField.GetHeight(50, 50));
        Guid id = context.Resources!.ReadIdentity(scenePath)!.Value;
        byte[] saved = File.ReadAllBytes(scenePath);
        context.Close(); context.Open(temp.Root); context.Resources!.AppendStarterResources(null);
        Assert.Equal(id, context.Resources.ReadIdentity(scenePath)); Assert.Equal(saved, File.ReadAllBytes(scenePath));
    }

    [Fact]
    public void StarterBindingsPreserveExistingChoices()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Starter", r => r.AppendStarterResources(null));
        var resources = context.Resources!;
        string lab = Path.Combine(temp.Root, "Lab");
        Assert.Equal(FolderSystem.Xyl, resources.ReadFolderBinding(lab));
        Assert.Equal(FolderSystem.Xys, resources.ReadFolderBinding(Path.Combine(temp.Root, "Entities")));
        Assert.Equal(FolderSystem.Xyv, resources.ReadFolderBinding(Path.Combine(temp.Root, "Graphics")));
        Assert.Equal(FolderSystem.Xyr, resources.ReadFolderBinding(Path.Combine(temp.Root, "Simulation")));
        resources.SetFolderBinding(lab, null);
        resources.AppendStarterResources(null);
        Assert.Null(resources.ReadFolderBinding(lab));
        context.Close(); context.Open(temp.Root);
        Assert.Null(context.Resources!.ReadFolderBinding(lab));
    }

    [Fact]
    public void LegacyGraphicsAppendPreservesReferencesAndSource()
    {
        using var source = new TestAssetProject(); using var target = new TestAssetProject();
        var library = VectorAssetLibrary.ForProject(source.Root); library.EnsureTypedRoots();
        var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string part = library.SaveTyped(VectorAssetLibrary.Elements, "Part", shape);
        Guid id = library.GetOrCreateId(part);
        var composite = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite); composite.AddReference(library, id);
        string symbol = library.SaveTyped(VectorAssetLibrary.Composites, "Symbol", composite);
        byte[] original = File.ReadAllBytes(part);
        var context = new ProjectContext(); context.Create(target.Root, "Target"); var resources = context.Resources!;
        Assert.Equal(2, resources.AppendStarterResources(library.DirectoryPath));
        var imported = new VectorAssetLibrary(Path.Combine(target.Root, "Graphics"));
        string copied = imported.Find(id)!; Assert.NotNull(copied); Assert.Equal(original, File.ReadAllBytes(copied));
        string copiedSymbol = imported.Find(library.GetOrCreateId(symbol))!;
        using var stream = imported.OpenResolved(copiedSymbol); Assert.True(stream.Length > 0);
        Assert.Contains(resources.ReferenceReport.References, r => r.SourcePath == copiedSymbol && r.TargetId == id);
        Assert.Equal(0, resources.AppendStarterResources(library.DirectoryPath));
        Assert.Equal(original, File.ReadAllBytes(part)); Assert.Equal(id, library.GetOrCreateId(part));
    }

    [Fact]
    public void ConflictingNameDoesNotOverwriteExistingFile()
    {
        using var source = new TestAssetProject(); using var target = new TestAssetProject();
        var library = VectorAssetLibrary.ForProject(source.Root); library.EnsureTypedRoots();
        var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        library.SaveTyped(VectorAssetLibrary.Elements, "Part", shape);
        var context = new ProjectContext(); context.Create(target.Root, "Target", r => r.AppendStarterResources(null));
        var resources = context.Resources!; string folder = Path.Combine(target.Root, "Graphics", "Elements");
        string path = resources.CreateFile(folder, "Part.svg"); byte[] original = File.ReadAllBytes(path);
        Guid id = resources.ReadIdentity(path)!.Value;
        Assert.Throws<IOException>(() => resources.AppendStarterResources(library.DirectoryPath));
        Assert.Equal(original, File.ReadAllBytes(path)); Assert.Equal(id, resources.ReadIdentity(path));
    }
}