using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01CDR03
{
    [Fact]
    public void NavigationKeepsPageReachableAfterExtremePanAndZoom()
    {
        var camera=new XyvCamera2D(); camera.Resize(600,400);
        camera.Fit(0,0,100,100);
        camera.ZoomAt(new(300,200),1e-12);
        camera.Pan(10000000,-10000000);
        camera.Constrain(new(0,0,100,100),1.76);
        Assert.Equal(1.76,camera.Scale);
        Assert.Equal(new XyvPoint(0,100),camera.Center);
        camera.Fit(20,30,40,20);
        Assert.Equal(new XyvPoint(40,40),camera.Center);
    }
}