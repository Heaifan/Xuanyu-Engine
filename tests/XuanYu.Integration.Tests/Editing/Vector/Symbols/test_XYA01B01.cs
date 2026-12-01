using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA01B01
{
    [Theory]
    [InlineData(SymbolDocumentKind.Primitive)]
    [InlineData(SymbolDocumentKind.Composite)]
    public void SymbolKindSurvivesEditingAndClear(SymbolDocumentKind kind)
    {
        var doc = XyvDocument.CreateSymbol(kind);
        Assert.Equal(kind, doc.SymbolKind);
        Assert.Empty(doc.Layers); Assert.False(doc.CanUndo);
        doc.AddRectangle(10, 10, 80, 60);
        doc.AddCircle(50, 50, 10);
        doc.Translate(0, 5, 0);
        doc.Undo(); doc.Redo();
        Assert.Equal(kind, doc.SymbolKind);
        doc.Clear(); Assert.Empty(doc.Layers); Assert.Equal(kind, doc.SymbolKind);
        doc.Undo(); Assert.Equal(2, doc.Layers.Count);
        Assert.Equal(kind, doc.SymbolKind);
    }

    [Theory]
    [InlineData(SymbolDocumentKind.Primitive)]
    [InlineData(SymbolDocumentKind.Composite)]
    public void SaveMoveReloadAndExportKeepSymbolKind(SymbolDocumentKind kind)
    {
        var dir = Directory.CreateTempSubdirectory("xya-b01-");
        try
        {
            var library = new VectorAssetLibrary(dir.FullName);
            var doc = XyvDocument.CreateSymbol(kind);
            doc.AddRectangle(10, 10, 80, 60);
            var folder = library.CreateFolder("", "Custom");
            var output = doc.PrepareAsset(VectorExportKind.Original, 0,
                VectorExportRange.Auto, null, null, 5);
            string path = library.Save(folder, "Symbol", output);
            var id = library.GetOrCreateId(path);
            path = library.Move(path, "", "Renamed");
            Assert.Equal(path, library.Find(id));
            var loaded = new XyvDocument();
            using (var input = File.OpenRead(path)) loaded.Open(input);
            Assert.Equal(kind, loaded.SymbolKind); Assert.True(loaded.HasDrawable);
            using var target = new MemoryStream(); loaded.Export(target); target.Position = 0;
            var root = XElement.Load(target);
            Assert.Equal(kind == SymbolDocumentKind.Primitive ? "primitive" : "composite",
                (string?)root.Attribute("data-xya-symbol"));
            Assert.NotNull(root.Element(root.Name.Namespace + "rect"));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void GeometryCanBeCopiedAcrossSymbolKindsWithoutChangingTargetKind()
    {
        var source = XyvDocument.CreateSymbol(SymbolDocumentKind.Primitive);
        source.AddRectangle(10, 10, 30, 20);
        var target = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        target.PasteLayers(source.CopyLayers([0]));
        Assert.Equal(SymbolDocumentKind.Composite, target.SymbolKind);
        Assert.Single(target.Layers); Assert.True(target.HasDrawable);
        target.Undo(); Assert.Empty(target.Layers);
        Assert.Equal(SymbolDocumentKind.Composite, target.SymbolKind);
    }

    [Fact]
    public void ExistingSvgRemainsAnOrdinaryVectorDocument()
    {
        var doc = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><circle cx='50' cy='50' r='20'/></svg>");
        Assert.Equal(SymbolDocumentKind.None, doc.SymbolKind);
        Assert.True(doc.HasDrawable);
    }
}