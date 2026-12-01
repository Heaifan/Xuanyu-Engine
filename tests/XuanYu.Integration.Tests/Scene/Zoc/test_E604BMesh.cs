using System.Numerics;
using Xunit;
using XuanYu.Editor.Pages;
using XuanYu.World.Zoc;

namespace XuanYu.Integration.Tests;

public sealed class test_E604BMesh
{
    [Fact]
    public void Surface_UsesHeightFunctionAndDoesNotChangeMask()
    {
        var profile = new ZocProfile(12, 5, 2);
        var first = ZocBuilder.Build([new(0, 0)], profile).Mask;
        var second = ZocBuilder.Build([new(6, 0)], profile).Mask;
        var comparison = ZocComparison.Compare(first, second);
        double area = comparison.Overlap.Area;
        var mesh = ZocSurfaceMesh.Build(comparison, ZocViewStyle.Default, 1,
            (x, y) => new Vector3((float)x, (float)y, (float)(x + 2 * y)))!;
        Assert.True(mesh.IndexCount > 0);
        Assert.Equal(area, comparison.Overlap.Area);
        var data = mesh.Vertices.Span;
        for (int i = 0; i < data.Length; i += 7)
        {
            Assert.InRange(Math.Abs(data[i + 2] - data[i] - 2 * data[i + 1]), 0f, .001f);
            Assert.InRange(data[i + 6], 0f, 1f);
        }
    }

    [Fact]
    public void Surface_NoFillOrBordersReturnsNoMeshAndMissingHeightDoesNotBridge()
    {
        var profile = new ZocProfile(12, 5, 2);
        var first = ZocBuilder.Build([new(0, 0)], profile).Mask;
        var second = ZocBuilder.Build([], profile).Mask;
        var comparison = ZocComparison.Compare(first, second);
        var hidden = ZocViewStyle.Default with { Fill = false, Outline = false, Contact = false };
        Assert.Null(ZocSurfaceMesh.Build(comparison, hidden, 0, (x, y) => Vector3.Zero));
        Assert.Null(ZocSurfaceMesh.Build(comparison, ZocViewStyle.Default, 0, (x, y) => null));
    }

    [Fact]
    public void Surface_InterpolatesBoundaryAndPreservesApproximateVisibleArea()
    {
        var profile = new ZocProfile(112, 25, 2);
        var first = ZocBuilder.Build([new(0, 0)], profile).Mask;
        var second = ZocBuilder.Build([new(20, 0)], profile).Mask;
        var comparison = ZocComparison.Compare(first, second);
        var style = ZocViewStyle.Default with { Outline = false, Contact = false };
        var mesh = ZocSurfaceMesh.Build(comparison, style, 0,
            (x, y) => new Vector3((float)x, (float)y, 0))!;
        var vertices = mesh.Vertices.ToArray();
        var indices = mesh.Indices.Span;
        double area = 0;
        bool interpolated = false;
        for (int i = 0; i < vertices.Length; i += 7)
            interpolated |= Math.Abs(vertices[i] - Math.Round(vertices[i])) > .001;
        for (int i = 0; i < indices.Length; i += 3)
        {
            int a = (int)indices[i] * 7, b = (int)indices[i + 1] * 7, c = (int)indices[i + 2] * 7;
            area += Math.Abs((vertices[b] - vertices[a]) * (vertices[c + 1] - vertices[a + 1]) -
                (vertices[b + 1] - vertices[a + 1]) * (vertices[c] - vertices[a])) / 2d;
        }
        double expected = comparison.FirstOnly.Area + comparison.SecondOnly.Area + comparison.Overlap.Area;
        Assert.True(interpolated);
        Assert.InRange(area, expected * .95, expected * 1.05);
    }

    [Fact]
    public void Surface_RoundOutlineUsesRefinedSegments()
    {
        const double radius = 25, step = 2;
        var profile = new ZocProfile(112, radius, step);
        var first = ZocBuilder.Build([new(0, 0)], profile).Mask;
        var second = ZocBuilder.Build([], profile).Mask;
        var style = ZocViewStyle.Default with { Fill = false, Contact = false };
        var mesh = ZocSurfaceMesh.Build(ZocComparison.Compare(first, second), style, 0,
            (x, y) => new Vector3((float)x, (float)y, 0))!;
        Assert.True(mesh.IndexCount > 0);
        var vertices = mesh.Vertices.ToArray();
        var indices = mesh.Indices.Span;
        for (int i = 0; i < indices.Length; i += 3)
            for (int j = 0; j < 3; j++)
            {
                int a = (int)indices[i + j] * 7, b = (int)indices[i + (j + 1) % 3] * 7;
                var p = new Vector2(vertices[a], vertices[a + 1]);
                var q = new Vector2(vertices[b], vertices[b + 1]);
                Assert.InRange(Vector2.Distance(p, q), 0f, .71f);
                Assert.InRange((double)p.Length(), radius - 2 * step, radius + 2 * step);
            }
    }
}