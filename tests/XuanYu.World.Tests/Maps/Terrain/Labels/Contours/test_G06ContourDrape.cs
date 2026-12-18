using Xunit;
using XuanYu.Editor.Preview.Terrain;
using XuanYu.Render;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G06ContourDrape
{
    [Fact]
    public void SurfaceIndex_InterpolatesVisibleTriangles()
    {
        var surface = new GeoContourSurface(Plane());
        Assert.InRange(surface.HeightAt(25f, 35f)!.Value, 204.24f, 204.26f);
        Assert.Null(surface.HeightAt(300f, 0f));
    }

    private static RenderMesh Plane()
    {
        var data = new List<float>();
        Add(data, -200f, -200f); Add(data, 200f, -200f);
        Add(data, 200f, 200f); Add(data, -200f, -200f);
        Add(data, 200f, 200f); Add(data, -200f, 200f);
        return new RenderMesh("test/contour-surface", data.ToArray());
    }

    private static void Add(List<float> data, float x, float y)
    {
        data.AddRange([x, y, 200f + 0.1f * x + 0.05f * y, 1f, 1f, 1f, 1f]);
    }
}