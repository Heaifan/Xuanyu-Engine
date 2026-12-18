using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAAssetSelection
{
    [Fact]
    public void OnlySelectedLayersAreExportedAndOriginalIsUnchanged()
    {
        var doc = new XyvDocument();
        doc.AddRectangle(10,10,20,10); doc.AddLine(10,10,30,20); doc.AddCircle(80,80,10);
        string original = doc.Svg; bool canUndo = doc.CanUndo;
        var part = doc.ExtractAssetSelection([0,1]);
        Assert.Equal(SymbolDocumentKind.Primitive,part.SymbolKind);
        Assert.Equal(new[]{"rect","line"},part.Layers.ToArray());
        var export = part.PrepareAsset(VectorExportKind.Original,0,VectorExportRange.Auto,null,null,0);
        Assert.InRange(export.ViewBox.Width,19,23);
        Assert.InRange(export.ViewBox.Height,9,13);
        Assert.Equal(original,doc.Svg); Assert.Equal(canUndo,doc.CanUndo);
        Assert.Equal(100,doc.ViewBox.Width); Assert.Equal(3,doc.Layers.Count);
        doc.Undo(); Assert.Equal(2,doc.Layers.Count);
    }

    [Fact]
    public void ExtractedGroupPreservesTransformAndUnselectedSiblingsAreExcluded()
    {
        var doc = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><g transform='translate(12 5)'><rect x='10' y='10' width='20' height='10'/></g><circle cx='80' cy='80' r='8'/></svg>");
        var part = doc.ExtractAssetSelection([0]);
        Assert.Single(part.Layers); Assert.Equal("g",part.Layers[0]);
        Assert.Equal(doc.LayerBounds(0),part.LayerBounds(0));
        Assert.DoesNotContain("circle",part.Svg);
        Assert.Equal(SymbolDocumentKind.None,part.WithAssetKind(SymbolDocumentKind.None).SymbolKind);
        Assert.Equal(SymbolDocumentKind.Composite,part.WithAssetKind(SymbolDocumentKind.Composite).SymbolKind);
        Assert.Equal(SymbolDocumentKind.Primitive,part.SymbolKind);
        Assert.Throws<InvalidOperationException>(()=>doc.ExtractAssetSelection([]));
    }

    [Fact]
    public void SelectedReferenceRetainsGuidAndSavesAsComposite()
    {
        var directory=Directory.CreateTempSubdirectory("xya-selection-");
        try
        {
            var library=new VectorAssetLibrary(directory.FullName);
            var primitive=XyvDocument.CreateSymbol(SymbolDocumentKind.Primitive);
            primitive.AddRectangle(20,20,60,40);
            var id=library.GetOrCreateId(library.Save("frame",primitive));
            var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
            int index=doc.AddReference(library,id); doc.AddCircle(80,80,5);
            var part=doc.ExtractAssetSelection([index]);
            Assert.Single(part.Layers); Assert.Equal(SymbolDocumentKind.Composite,part.SymbolKind);
            Assert.Equal(id,part.ReferenceId(0));
            Assert.Throws<InvalidOperationException>(()=>part.WithAssetKind(SymbolDocumentKind.Primitive));
            string path=library.Save("selection",part);
            var reopened=new XyvDocument(); using var stream=File.OpenRead(path); reopened.Open(stream);
            Assert.Equal(id,reopened.ReferenceId(0)); Assert.True(reopened.HasDrawable);
            Assert.Equal(2,doc.Layers.Count);
        }
        finally { directory.Delete(true); }
    }
}