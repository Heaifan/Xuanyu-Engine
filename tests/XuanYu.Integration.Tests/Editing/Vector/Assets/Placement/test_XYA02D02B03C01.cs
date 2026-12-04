using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02B03C01
{
    [Theory]
    [InlineData(SymbolDocumentKind.None)]
    [InlineData(SymbolDocumentKind.Primitive)]
    [InlineData(SymbolDocumentKind.Composite)]
    public void InsertAtPointAndUndoInOneStep(SymbolDocumentKind kind)
    {
        var dir = Directory.CreateTempSubdirectory("xyv-placement-");
        try
        {
            var library = new VectorAssetLibrary(dir.FullName);
            library.EnsureTypedRoots();
            var source = XyvDocument.CreateSymbol(SymbolDocumentKind.Primitive);
            source.AddRectangle(10,10,20,20);
            var asset = source.PrepareAsset(VectorExportKind.Original, 0, VectorExportRange.Canvas, null, null, 0);
            var path = library.Save(VectorAssetLibrary.Elements, "Rect", asset);
            var id = library.GetOrCreateId(path);
            var doc = kind == SymbolDocumentKind.None ? XyvDocument.CreateBlank() : XyvDocument.CreateSymbol(kind);
            var point = new XyvPoint(140,90);
            int index = doc.InsertAsset(library,id,point);
            Assert.True(index >= 0); Assert.True(doc.HasDrawable); Assert.Equal(kind,doc.SymbolKind);
            Assert.Equal(kind == SymbolDocumentKind.Composite, doc.ReferenceIds.Contains(id));
            var bounds = doc.LayerBounds(index)!.Value;
            Assert.Equal(point.X + 20-source.ViewBox.CenterX, bounds.Center.X, 3);
            Assert.Equal(point.Y + 20-source.ViewBox.CenterY, bounds.Center.Y, 3);
            doc.Undo(); Assert.Empty(doc.Layers); Assert.False(doc.CanUndo);
            doc.Redo(); Assert.True(doc.HasDrawable);
            Assert.Equal(id,library.GetOrCreateId(path));
        }
        finally { dir.Delete(true); }
    }
}