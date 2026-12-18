using System.Numerics;
using Xunit;
using XuanYu.Editor.Preview.Terrain;
using XuanYu.Render;
using XuanYu.World.Maps;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G06AbsolutePalette
{
    [Theory]
    [InlineData(-100f, 0x5CBB6F)]
    [InlineData(0f, 0x5CBB6F)]
    [InlineData(200f, 0x72C96A)]
    [InlineData(800f, 0xA8D96D)]
    [InlineData(1600f, 0xD5DF83)]
    [InlineData(2800f, 0xEDCF79)]
    [InlineData(4200f, 0xBF9369)]
    [InlineData(6000f, 0xA9A5A0)]
    [InlineData(7000f, 0xA9A5A0)]
    public void LocalElevation_UsesAbsoluteColorStops(float meters, int hex)
    {
        var field = new TerrainHeightField(2, 2, 20f);
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++) field.SetHeight(x, y, meters);
        RenderMesh mesh = TerrainRenderMeshAdapter.Create(
            TerrainMeshBuilder.Build(field), TerrainDisplayMode.Elevation);
        Vector3 actual = Color(mesh, 0);
        Vector3 expected = Rgb(hex);
        Assert.InRange(Vector3.Distance(Vector3.Normalize(actual),
            Vector3.Normalize(expected)), 0f, 0.00002f);
    }

    [Fact]
    public void SameHeight_DifferentTileRanges_KeepSameBaseColor()
    {
        RenderMesh a = Make(200f, 0f);
        RenderMesh b = Make(200f, 5000f);
        Vector3 ca = Vector3.Normalize(Color(a, 0));
        Vector3 cb = Vector3.Normalize(Color(b, 0));
        Assert.InRange(Vector3.Distance(ca, cb), 0f, 0.00002f);
    }

    private static RenderMesh Make(float first, float other)
    {
        var field = new TerrainHeightField(2, 2, 20f);
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++) field.SetHeight(x, y, other);
        field.SetHeight(0, 0, first);
        return TerrainRenderMeshAdapter.Create(
            TerrainMeshBuilder.Build(field), TerrainDisplayMode.Elevation);
    }

    private static Vector3 Color(RenderMesh mesh, int vertex)
    {
        ReadOnlySpan<float> data = mesh.Vertices.Span;
        int i = vertex * 7 + 3;
        return new(data[i], data[i + 1], data[i + 2]);
    }

    private static Vector3 Rgb(int hex) => new(
        ((hex >> 16) & 255) / 255f,
        ((hex >> 8) & 255) / 255f,
        (hex & 255) / 255f);
}