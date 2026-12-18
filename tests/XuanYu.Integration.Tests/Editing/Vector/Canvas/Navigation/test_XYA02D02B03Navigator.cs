using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02B03Navigator
{
    [Fact]
    public void NavigatorFitsAndCentersNonZeroDocumentExtent()
    {
        var map = XyvNavigatorMap.Fit(new(-100,20,300,220),160,100);
        Assert.Equal(.4,map.Scale,8);
        Assert.Equal(new XyvPoint(0,10),map.ToScreen(new(-100,20)));
        Assert.Equal(new XyvPoint(160,90),map.ToScreen(new(300,220)));
        Assert.Equal(new XyvPoint(100,120),map.ToDocument(new(80,50)));
    }
    [Fact]
    public void ViewportCornersRoundTripAfterCameraZoomAndPan()
    {
        var camera = new XyvCamera2D(); camera.Resize(800,500);
        camera.Fit(-100,-50,400,200); camera.ZoomAt(new(400,250),2); camera.Pan(50,-20);
        var map = XyvNavigatorMap.Fit(new(-100,-50,300,150),150,90);
        foreach (var corner in new XyvPoint[] { new(0,0), new(800,500) })
        {
            var doc = camera.ToDocument(corner);
            var result = camera.ToScreen(map.ToDocument(map.ToScreen(doc)));
            Assert.Equal(corner.X,result.X,8); Assert.Equal(corner.Y,result.Y,8);
        }
    }
}