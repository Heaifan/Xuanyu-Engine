using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVAssetExport
{
    [Fact]
    public void AutoCropChangesCopyOnlyAndKeepsPadding()
    {
        var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='40' y='45' width='20' height='10'/></svg>");
        var export=doc.PrepareAsset(VectorExportKind.Original,0,VectorExportRange.Auto,null,null,5);
        Assert.Equal(39,export.ViewBox.X,3); Assert.Equal(44,export.ViewBox.Y,3);
        Assert.Equal(22,export.ViewBox.Width,3); Assert.Equal(12,export.ViewBox.Height,3);
        Assert.Equal(100,doc.ViewBox.Width); Assert.False(doc.CanUndo);
    }
    [Fact]
    public void AnimationAndStaticFrameExportHaveDifferentSemantics()
    {
        var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='20' height='20'><animate attributeName='x' from='10' to='50' dur='2s' fill='freeze'/></rect></svg>");
        var animation=doc.PrepareAsset(VectorExportKind.Original,0,VectorExportRange.Canvas,null,null,0);
        Assert.Single(animation.Animations); Assert.Equal(doc.ViewBox,animation.ViewBox);
        Assert.Throws<InvalidOperationException>(()=>doc.PrepareAsset(VectorExportKind.Original,0,VectorExportRange.Auto,null,null,5));
        var frame=doc.PrepareAsset(VectorExportKind.CurrentFrame,1,VectorExportRange.Auto,null,null,0);
        Assert.Empty(frame.Animations); Assert.Equal(30,frame.ViewBox.X,3); Assert.Equal(20,frame.ViewBox.Width,3);
        Assert.Single(doc.Animations);
    }
    [Fact]
    public void ClipboardDuplicatesSvgAndRemapsAnimationTarget()
    {
        var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect id='unit' x='10' y='10' width='20' height='20'><animate id='walk' attributeName='x' from='10' to='40' dur='2s'/></rect></svg>");
        var copy=doc.CopyLayers([0]);
        Assert.Single(doc.PasteLayers(copy)); Assert.Equal(2,doc.Layers.Count); Assert.Equal(2,doc.Animations.Count);
        var xml=XElement.Parse(doc.Svg);
        var ids=xml.Descendants().Attributes("id").Select(a=>a.Value).ToArray();
        Assert.Equal(4,ids.Distinct().Count()); Assert.Equal(2,doc.CreatePlayback().TrackCount);
        doc.Undo(); Assert.Single(doc.Layers); Assert.Single(doc.Animations);
    }
    [Fact]
    public void CutPasteAcrossPagesKeepsShapeAndUndo()
    {
        var source=new XyvDocument(); source.AddRectangle(10,10,20,20); source.AddCircle(50,50,10);
        string copy=source.CutLayers([0,1]); Assert.Empty(source.Layers); source.Undo(); Assert.Equal(2,source.Layers.Count);
        var target=new XyvDocument(); Assert.Equal(2,target.PasteLayers(copy).Length);
        Assert.Equal(source.Mesh!.Vertices.ToArray(),target.Mesh!.Vertices.ToArray());
    }
    [Fact]
    public void CompositeExportRequiresExplicitElementAndReference()
    {
        var dir=Directory.CreateTempSubdirectory("xyv-export-");
        try
        {
            var library=new VectorAssetLibrary(dir.FullName); library.EnsureTypedRoots();
            string folder=library.CreateFolder(VectorAssetLibrary.Composites,"units");
            var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='10 20 80 40'><rect x='30' y='25' width='20' height='10'/></svg>");
            string before=doc.Svg;
            Assert.Throws<InvalidOperationException>(()=>library.ExportTyped(folder,"unit",doc));
            Assert.Empty(library.Search("")); Assert.Equal(before,doc.Svg);
            string element=library.ExportTyped(VectorAssetLibrary.Elements,"part",doc);
            var composite=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
            composite.AddReference(library,library.GetOrCreateId(element));
            string path=library.ExportTyped(folder,"unit",composite);
            var raw=XElement.Load(path); var ns=raw.Name.Namespace;
            Assert.Single(raw.Descendants(ns+"use")); Assert.Empty(raw.Descendants(ns+"rect")); Assert.Empty(raw.Descendants(ns+"defs"));
            var opened=new XyvDocument(); library.OpenAsset(path,opened);
            Assert.Equal(library.GetOrCreateId(element),Assert.Single(opened.ReferenceIds));
            Assert.Equal(composite.ViewBox,opened.ViewBox);
            Assert.Equal(composite.Mesh!.Vertices.ToArray(),opened.Mesh!.Vertices.ToArray());
            Assert.Throws<IOException>(()=>library.ExportTyped(folder,"unit",composite));
            Assert.Equal(2,library.Search("").Count);
            string again=library.ExportTyped(folder,"another",opened);
            Assert.Equal(folder,library.FolderOf(again)); Assert.Single(library.BrowseFolder(VectorAssetLibrary.Elements));
            Assert.Throws<InvalidOperationException>(()=>library.ExportTyped(VectorAssetLibrary.Elements,"invalid",opened));
            Assert.Equal(3,library.Search("").Count);
        }
        finally { dir.Delete(true); }
    }
    [Fact]
    public void ExportGeometryToChosenElementFolderCreatesOnlyOneAsset()
    {
        var dir=Directory.CreateTempSubdirectory("xyv-element-");
        try
        {
            var library=new VectorAssetLibrary(dir.FullName);
            string folder=library.CreateFolder(VectorAssetLibrary.Elements,"units");
            var doc=new XyvDocument(); doc.AddCircle(30,30,10);
            string path=library.ExportTyped(folder,"unit",doc);
            Assert.Equal(folder,library.FolderOf(path)); Assert.Single(library.Search(""));
        }
        finally { dir.Delete(true); }
    }
}