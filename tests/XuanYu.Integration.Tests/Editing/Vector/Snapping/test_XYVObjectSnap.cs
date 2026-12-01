using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVObjectSnap
{
    [Fact]
    public void NestedUseProvidesTransformedSourceVertices()
    {
        var doc = XyvDocument.ParsePreview("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200">
              <defs><g id="part"><rect x="0" y="0" width="10" height="20"/></g>
                <g id="nested"><use href="#part" x="5" y="7" transform="scale(2)"/></g></defs>
              <use href="#nested" x="30" y="40" transform="translate(3 4)"/>
            </svg>
            """);
        var vertices = doc.GeometryVertices(0);
        Assert.Contains(new XyvPoint(43,58),vertices);
        Assert.Contains(new XyvPoint(63,98),vertices);
        Assert.Equal(4,vertices.Count);
        Assert.Contains(doc.AlignmentPoints(0), p =>
            Math.Abs(p.X - 53) <= 1e-5 && Math.Abs(p.Y - 78) <= 1e-5);
    }

    [Fact]
    public void SeparateAxesAlignWithoutPointCoincidence()
    {
        var result = XyvSnap.Move(new(0,0),new(9.5,19.6),[new(0,0)],
            [new(10,100),new(200,20)],1,10);
        Assert.False(result.Hit.Vertex);
        Assert.Equal(new XyvPoint(10,20),result.End);
        Assert.Equal(new XyvPoint(10,100),result.Hit.XGuide);
        Assert.Equal(new XyvPoint(200,20),result.Hit.YGuide);
    }

    [Fact]
    public void ReferenceMovesByItsRealCornerAndDoesNotChangeSource()
    {
        var doc = XyvDocument.ParsePreview("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <defs><g id="part"><rect x="0" y="0" width="10" height="10"/></g></defs>
              <use href="#part"/><use href="#part" x="30" y="40"/>
            </svg>
            """);
        var start = new XyvPoint(5,5); var end = new XyvPoint(24.7,34.8);
        var result = XyvSnap.Move(start,end,doc.GeometryVertices(0),doc.GeometryVertices(1),1,10);
        Assert.True(result.Hit.Vertex);
        var next = XyvObjectGesture.Preview(doc,XyvTool.Move,0,start,result.End);
        Assert.Contains(new XyvPoint(30,40),next.GeometryVertices(0));
        Assert.Equal(doc.GeometryVertices(1).ToArray(),next.GeometryVertices(1).ToArray());
        Assert.Contains(new XyvPoint(0,0),doc.GeometryVertices(0));
    }

    [Fact]
    public void ExactPointOverridesIndependentAxes()
    {
        var hit = XyvSnap.Point(new(9.7,19.7),1,10,[new(10,20),new(9.7,100),new(100,19.7)]);
        Assert.True(hit.Vertex);
        Assert.Equal(new XyvPoint(10,20),hit.Point);
    }
}