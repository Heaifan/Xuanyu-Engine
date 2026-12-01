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
        var xml=System.Xml.Linq.XElement.Parse(doc.Svg);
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
}