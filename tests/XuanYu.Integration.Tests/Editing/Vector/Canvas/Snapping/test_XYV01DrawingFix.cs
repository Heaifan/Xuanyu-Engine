using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01DrawingFix
{
    [Fact]
    public void GridMatchesCameraMinorGridAtMultipleZooms()
    {
        var camera=new XyvCamera2D(); camera.Resize(800,600);
        foreach (double factor in new[] { 1d, 5d, 2d, .1 })
        {
            camera.ZoomAt(new(400,300),factor);
            double step=camera.MajorGridStep/5;
            var result=XyvSnap.Point(new(3.37*step,-2.72*step),step,camera.Scale,[]);
            Assert.False(result.Vertex);
            Assert.Equal(3*step,result.Point.X,8); Assert.Equal(-3*step,result.Point.Y,8);
        }
    }
    [Fact]
    public void VertexOverridesGridOnlyWithinScreenThreshold()
    {
        XyvPoint[] targets=[new(10.3,10.6)];
        var hit=XyvSnap.Point(new(10,10),1,10,targets);
        Assert.True(hit.Vertex); Assert.Equal(targets[0],hit.Point);
        Assert.False(XyvSnap.Point(new(10,10),1,100,targets).Vertex);
    }
    [Fact]
    public void RectangleDragSnapsActualVertexNotPointer()
    {
        var doc=new XyvDocument(); doc.AddRectangle(1.2f,2.3f,10,10);
        var start=new XyvPoint(6.4,7.6); var end=new XyvPoint(15.4,16.6);
        var result=XyvSnap.Move(start,end,doc.GeometryVertices(0),[new(10.5,11.5)],1,10);
        Assert.True(result.Hit.Vertex);
        var draft=XyvObjectGesture.Preview(doc,XyvTool.Move,0,start,result.End);
        Assert.Contains(draft.GeometryVertices(0),p=>Math.Abs(p.X-10.5)<.0001 && Math.Abs(p.Y-11.5)<.0001);
        var grid=XyvSnap.Move(start,end,doc.GeometryVertices(0),[],1,10);
        var next=XyvObjectGesture.Preview(doc,XyvTool.Move,0,start,grid.End);
        Assert.Contains(next.GeometryVertices(0),p=>Math.Abs(p.X-Math.Round(p.X))<.0001 && Math.Abs(p.Y-Math.Round(p.Y))<.0001);
    }
    [Fact]
    public void RotatedRectangleProvidesRealCornersAndLineCanJoinThem()
    {
        var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='20' width='20' height='20' transform='rotate(90 10 20)'/><line x1='0' y1='0' x2='8' y2='18' stroke='black'/></svg>");
        var points=doc.SnapVertices(1);
        Assert.Equal(4,points.Count);
        var target=XyvSnap.Point(new(9.8,20.3),1,10,points);
        Assert.True(target.Vertex);
        doc.MoveLineEndpoint(1,1,target.Point);
        Assert.Equal("line",doc.Tree[1].Kind);
        var endpoint=doc.GeometryVertices(1)[1];
        Assert.Equal(target.Point.X,endpoint.X,4); Assert.Equal(target.Point.Y,endpoint.Y,4);
        doc.Undo(); Assert.Equal(8,doc.GeometryVertices(1)[1].X,4);
    }
    [Fact]
    public void ResizingBasicPrimitiveDoesNotScaleStrokeWidth()
    {
        var doc=new XyvDocument(); doc.AddRectangle(10,10,20,20); doc.SetPaint(0,"blue","black",1);
        var frame=doc.SelectionFrame(0)!.Value;
        var start=frame.Project(new(frame.Bounds.Right,frame.Bounds.Bottom));
        var draft=XyvResizeGesture.Preview(doc,0,XyvHandle.BottomRight,start,new(50,60),false,false);
        Assert.Contains(draft.GeometryVertices(0),p=>Math.Abs(p.X-50)<.0001 && Math.Abs(p.Y-60)<.0001);
        Assert.Equal(1,draft.DocumentStrokeWidth(0).Min,4); Assert.Equal(1,draft.DocumentStrokeWidth(0).Max,4);
        var scaled=XyvObjectGesture.Preview(draft,XyvTool.Scale,0,new(50,60),new(70,85));
        Assert.Equal(1,scaled.DocumentStrokeWidth(0).Max,4);
    }
    [Fact]
    public void ImportedScaleIsReportedAndNewLineStartsAtOne()
    {
        var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><line x1='0' y1='0' x2='20' y2='20' stroke='black' stroke-width='1' transform='scale(2 3)'/></svg>");
        Assert.Equal(2,doc.DocumentStrokeWidth(0).Min,4); Assert.Equal(3,doc.DocumentStrokeWidth(0).Max,4);
        doc.AddLine(10,10,40,40); Assert.Equal("1",doc.PaintValue(1,"stroke-width"));
    }
}