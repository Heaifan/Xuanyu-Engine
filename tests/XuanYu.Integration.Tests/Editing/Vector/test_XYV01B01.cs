using System.Text;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B01
{
    [Fact]
    public void OffsetRectangularViewBoxSurvivesEditAndUndo()
    {
        const string svg = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='-50,20,200,80'><rect x='0' y='30' width='20' height='10'/></svg>";
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(svg));
        var doc = new XyvDocument(); doc.Open(source);
        Assert.Equal(new SvgViewBox(-50, 20, 200, 80), doc.ViewBox);
        var mesh = doc.Mesh!;
        using var comparison = new MemoryStream(Encoding.UTF8.GetBytes(svg));
        Assert.Equal(mesh.Vertices.ToArray(), SvgMeshReader.Read("original", comparison).Vertices.ToArray());
        doc.Delete(0); Assert.Null(doc.Mesh);
        Assert.Equal(new SvgViewBox(-50, 20, 200, 80), doc.ViewBox);
        doc.Undo(); Assert.Same(mesh, doc.Mesh);
        Assert.Equal(new SvgViewBox(-50, 20, 200, 80), doc.ViewBox);
    }

    [Fact]
    public void CameraFitsOffsetBoxWithoutDistortingAspectRatio()
    {
        var camera = new XyvCamera2D(); camera.Resize(448, 248);
        camera.Fit(-50, 20, 200, 80);
        Assert.Equal(2, camera.Scale);
        Assert.Equal(new XyvPoint(224, 124), camera.ToScreen(new(50, 60)));
        Assert.Equal(new XyvPoint(24, 44), camera.ToScreen(new(-50, 20)));
        Assert.Equal(new XyvPoint(-50, 20), camera.ToDocument(new(24, 44)));
    }

    [Fact]
    public void ZoomAnchorsCursorAndPanMovesInScreenPixels()
    {
        var camera = new XyvCamera2D(); camera.Resize(800, 600);
        camera.Fit(0, 0, 100, 100);
        var screen = new XyvPoint(141, 213);
        var anchor = camera.ToDocument(screen);
        camera.ZoomAt(screen, 1.7);
        var after = camera.ToScreen(anchor);
        Assert.Equal(screen.X, after.X, 8); Assert.Equal(screen.Y, after.Y, 8);
        camera.Pan(25, -12); after = camera.ToScreen(anchor);
        Assert.Equal(166, after.X, 8); Assert.Equal(201, after.Y, 8);
        var center = camera.Center; camera.ResetScale();
        Assert.Equal(1, camera.Scale, 8); Assert.Equal(center, camera.Center);
    }

    [Fact]
    public void ResizeKeepsCenterAndGridSpacingAdaptsToZoom()
    {
        var camera = new XyvCamera2D(); camera.Resize(600, 400);
        camera.Fit(-200, -100, 400, 200);
        var center = camera.Center;
        camera.Resize(800, 600);
        Assert.Equal(new XyvPoint(400, 300), camera.ToScreen(center));
        var before = camera.MajorGridStep;
        camera.ZoomAt(new(400, 300), 10);
        Assert.True(camera.MajorGridStep < before);
        Assert.InRange(camera.MajorGridStep * camera.Scale, 60, 300);
    }
}