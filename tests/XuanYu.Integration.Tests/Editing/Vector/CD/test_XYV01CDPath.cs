using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01CDPath
{
    [Fact]
    public void NormalizeRelativeAndShorthandWithoutFlattening()
    {
        var path=XyvPath.Parse("M10 10 c 1 2 3 4 5 6 s 2 3 4 5 h 7 v -2 z");
        Assert.Equal("M 10 10 C 11 12 13 14 15 16 C 17 18 17 19 19 21 L 26 21 L 26 19 Z",path.ToString());
    }
    [Fact]
    public void CompactArcFlagsRemainDistinct()
    {
        var path=XyvPath.Parse("M0 0 A10 20 0 0110 20");
        Assert.Equal("M 0 0 A 10 20 0 0 1 10 20",path.ToString());
    }
    [Fact]
    public void SplitCubicPreservesCurveAtHalfAndEndpoints()
    {
        var path=XyvPath.Parse("M0 0 C0 8 8 8 8 0"); path.Split(1);
        Assert.Equal("M 0 0 C 0 4 2 6 4 6 C 6 6 8 4 8 0",path.ToString());
    }
    [Fact]
    public void RectangleConversionAndNodeEditUseRealDocumentHistory()
    {
        var doc=new XyvDocument(); doc.AddRectangle(10,10,20,30); var original=doc.Svg;
        doc.ConvertToPath(0); var before=doc.Svg;
        var handle=doc.PathHandles(0).First(h=>h.Segment==1 && h.IsAnchor);
        doc.MovePathHandle(0,handle.Segment,handle.Slot,new(40,10));
        Assert.Equal(new XyvPoint(40,10),doc.PathHandles(0).First(h=>h.Segment==1 && h.IsAnchor).Position);
        doc.Undo(); Assert.Equal(before,doc.Svg); doc.Undo(); Assert.Equal(original,doc.Svg);
    }
    [Fact]
    public void SharpAndSmoothCubicAnchorUseRealHandles()
    {
        var path=XyvPath.Parse("M0 0 C2 0 4 2 6 2 C8 2 10 4 12 4");
        path.SetAnchorMode(1,false);
        Assert.Equal(new XyvPoint(6,2),path.Handles.Single(h=>h.Segment==1 && h.Slot==2).Position);
        path.SetAnchorMode(1,true);
        Assert.NotEqual(new XyvPoint(6,2),path.Handles.Single(h=>h.Segment==2 && h.Slot==0).Position);
    }
    [Fact]
    public void DeleteAnchorAndUndoRestorePath()
    {
        var doc=new XyvDocument(); doc.AddPath("M0 0 L10 0 L10 10 L0 10 Z",true);
        var before=doc.Svg; doc.DeletePathAnchor(0,2);
        Assert.Equal(3,doc.PathHandles(0).Count(h=>h.IsAnchor));
        doc.Undo(); Assert.Equal(before,doc.Svg);
    }
}