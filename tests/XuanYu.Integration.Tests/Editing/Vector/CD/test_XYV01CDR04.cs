using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01CDR04
{
    [Fact]
    public void InsertAtQuarterAndConvertToCubicWithoutMovingEndpoints()
    {
        var doc=new XyvDocument(); doc.AddLine(10,20,70,20); doc.ConvertToPath(0);
        var before=doc.Svg;
        doc.InsertLineAnchor(0,1,.25);
        Assert.Equal(new XyvPoint(25,20),doc.PathHandles(0).Single(h=>h.Segment==1 && h.IsAnchor).Position);
        doc.CurveLine(0,2);
        var handles=doc.PathHandles(0).Where(h=>h.Segment==2).ToArray();
        Assert.Equal(3,handles.Length);
        Assert.Equal(new XyvPoint(70,20),handles[^1].Position);
        Assert.All(handles,h=>Assert.Equal(20d,h.Position.Y));
        doc.MovePathHandle(0,2,0,new(40,40));
        Assert.Equal(new XyvPoint(40,40),doc.PathHandles(0).Single(h=>h.Segment==2 && h.Slot==0).Position);
        doc.Undo(); doc.Undo(); doc.Undo(); Assert.Equal(before,doc.Svg);
    }
    [Fact]
    public void SmoothAnchorCreatesCubicHandlesOnAdjacentLines()
    {
        var path=XyvPath.Parse("M0 0 L30 30 L60 0"); path.SetAnchorMode(1,true);
        Assert.Equal(4,path.Handles.Count(h=>!h.IsAnchor));
        Assert.Equal(new XyvPoint(30,30),path.Handles.Single(h=>h.Segment==1 && h.IsAnchor).Position);
    }
    [Fact]
    public void PaintEditPreservesOtherStyleAndUndo()
    {
        var doc=new XyvDocument(); doc.ApplySource("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <rect width="20" height="20" style="fill:#112233;stroke:#445566;stroke-width:2"/>
            </svg>
            """);
        var before=doc.Svg;
        doc.SetPaintValue(0,"fill","#abcdef");
        Assert.Equal("#abcdef",doc.PaintValue(0,"fill"));
        Assert.Equal("#445566",doc.PaintValue(0,"stroke"));
        Assert.Equal("2",doc.PaintValue(0,"stroke-width"));
        doc.Undo(); Assert.Equal(before,doc.Svg);
    }
}