using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_E605AAssetLibrary : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("xye-e605-");
    private VectorAssetLibrary Library => VectorAssetLibrary.ForProject(_root.FullName);

    [Fact]
    public void SavedAssetAppearsInWorldBeforeAnyMeshIsLoaded()
    {
        var catalog = new SvgAssetCatalog();
        var icons = new UnitIconLibrary(catalog, _root.FullName);
        Assert.Empty(icons.Search("自定义", ""));
        var document = Rectangle();
        string path = SaveComposite("Test asset", document);
        Library.Save("Old asset", document);
        Assert.Equal(path, Assert.Single(icons.Search("自定义", "")).SourcePath);
        Assert.Equal(path, Assert.Single(icons.Search("自定义", "test ASSET")).SourcePath);
        Assert.Equal(0, catalog.LoadedCount);
        using var resolved = Library.OpenResolved(path, baseFrame:true);
        var entry = catalog.RegisterManaged(path, Library.GetOrCreateId(path), resolved.ToArray());
        var mesh = catalog.Resolve(entry.Id);
        Assert.True(mesh.TriangleCount > 0);
        Assert.Same(mesh, catalog.Resolve(catalog.RegisterManaged(path, Library.GetOrCreateId(path), resolved.ToArray()).Id));
        Assert.Single(icons.Search("自定义", "Test asset"));
        Assert.Equal(1, catalog.LoadedCount);
    }

    [Fact]
    public void NewLibraryAndCatalogDiscoverExistingSvgWithoutRuntimeState()
    {
        string path = SaveComposite("Persistent", Rectangle());
        File.WriteAllText(Path.Combine(Library.DirectoryPath, "ignored.txt"), "not an asset");
        var next = VectorAssetLibrary.ForProject(_root.FullName);
        Assert.Equal(path, Assert.Single(next.Search("persist")));
        var catalog = new SvgAssetCatalog();
        var icons = new UnitIconLibrary(catalog, _root.FullName);
        Assert.Equal(path, Assert.Single(icons.Search("全部", "persistent")).SourcePath);
        Assert.Equal(0, catalog.LoadedCount);
        var reopened = new XyvDocument(); next.OpenAsset(path,reopened);
        Assert.True(reopened.HasDrawable);
        Assert.Single(reopened.ReferenceIds);
    }

    [Fact]
    public void SavingAnimationPreservesOriginalAnimationSource()
    {
        var document = new XyvDocument();
        document.ApplySource("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <rect x="10" y="10" width="20" height="20">
                <animate attributeName="x" from="10" to="40" dur="2s" repeatCount="indefinite"/>
              </rect>
            </svg>
            """);
        string path = Library.Save("Animated", document);
        using var stream = File.OpenRead(path);
        var reopened = new XyvDocument(); reopened.Open(stream);
        Assert.Single(reopened.Animations);
        Assert.Contains("repeatCount=\"indefinite\"", reopened.Svg);
    }

    [Fact]
    public void InvalidAndDuplicateSavesDoNotReplaceExistingAssets()
    {
        var library = Library;
        Assert.Throws<InvalidOperationException>(() => library.Save("Empty", new XyvDocument()));
        Assert.Throws<ArgumentException>(() => library.Save("../Escape", Rectangle()));
        Assert.Empty(library.Search(""));
        string path = library.Save("Existing", Rectangle());
        string before = File.ReadAllText(path);
        var changed = Rectangle(); changed.AddCircle(50, 50, 10);
        Assert.Throws<IOException>(() => library.Save("Existing", changed));
        Assert.Equal(before, File.ReadAllText(path));
    }

    private string SaveComposite(string name,XyvDocument source)
    {
        var library=Library;
        var path=library.SaveTyped(VectorAssetLibrary.Elements,"Source",source);
        var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        doc.AddReference(library,library.GetOrCreateId(path));
        return library.SaveTyped(VectorAssetLibrary.Composites,name,doc);
    }

    private static XyvDocument Rectangle()
    {
        var document = new XyvDocument(); document.AddRectangle(10, 10, 20, 20);
        return document;
    }

    public void Dispose() => _root.Delete(recursive: true);
}