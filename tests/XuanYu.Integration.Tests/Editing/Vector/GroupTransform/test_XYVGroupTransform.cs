using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVGroupTransform
{
    [Theory]
    [InlineData(XyvTool.Move, 10, 20, 30, 20, 35, 15, 55, 15)]
    [InlineData(XyvTool.Rotate, 45, 15, 25, 35, 25, 5, 25, 25)]
    [InlineData(XyvTool.Scale, 45, 15, 65, 15, 5, 15, 45, 15)]
    public void SelectedLayersShareOneDocumentTransform(XyvTool tool, double sx, double sy,
        double ex, double ey, double ax, double ay, double bx, double by)
    {
        var doc=XyvDocument.CreateBlank();
        doc.AddRectangle(10,10,10,10); doc.AddRectangle(30,10,10,10); doc.AddRectangle(80,80,10,10);
        var before=doc.Svg;
        var draft=XyvObjectGesture.Preview(doc,tool,new[]{0,1},new(sx,sy),new(ex,ey));
        Assert.Equal(before,doc.Svg);
        Assert.True(doc.ApplyPreview(draft));
        Near(doc,0,ax,ay); Near(doc,1,bx,by); Near(doc,2,85,85);
        doc.Undo(); Assert.Equal(before,doc.Svg);
        doc.Redo(); Near(doc,0,ax,ay); Near(doc,1,bx,by);
    }

    private static void Near(XyvDocument doc,int index,double x,double y)
    {
        var center=doc.LayerBounds(index)!.Value.Center;
        Assert.InRange(center.X,x-.01,x+.01); Assert.InRange(center.Y,y-.01,y+.01);
    }
}