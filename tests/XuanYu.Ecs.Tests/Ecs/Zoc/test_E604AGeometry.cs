using Xunit;
using XuanYu.World.Zoc;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_E604AGeometry
{
    [Fact]
    public void EmptyAndSingleDisk_HaveKnownStatistics()
    {
        var profile = new ZocProfile(10, 1.5, 2);
        var empty = ZocBuilder.Build([], profile);
        Assert.Empty(empty.Mask.Cells);
        Assert.Equal(0, empty.GraphComponents);
        Assert.Equal(default(ZocStatistics), empty.Mask.Measure());
        var single = ZocBuilder.Build([new(1, 1)], profile);
        Assert.Equal(new ZocCell(0, 0), Assert.Single(single.Mask.Cells));
        Assert.Equal(1, single.GraphComponents);
        Assert.Equal(new ZocStatistics(4, 8, 2, 2, 1), single.Mask.Measure());
    }

    [Fact]
    public void StrictDistance_SplitsAndReconnects()
    {
        var p = new ZocProfile(10, 1.5, 1);
        var apart = ZocBuilder.Build([new(.5, .5), new(10.5, .5)], p);
        var joined = ZocBuilder.Build([new(.5, .5), new(9.5, .5)], p);
        Assert.Equal(2, apart.GraphComponents);
        Assert.Equal(2, apart.Mask.Measure().MaskComponents);
        Assert.Equal(1, joined.GraphComponents);
        Assert.Equal(1, joined.Mask.Measure().MaskComponents);
        Assert.DoesNotContain(new ZocCell(5, 0), apart.Mask.Cells);
        Assert.Contains(new ZocCell(5, 0), joined.Mask.Cells);
    }

    [Fact]
    public void TriangleFillsOnlyClosedLinks_AndLargerHoleRemains()
    {
        ZocPoint[] triangle = [new(.5, .5), new(12.5, .5), new(6.5, 10.5)];
        var closed = ZocBuilder.Build(triangle, new(14, 1.5, 1));
        var open = ZocBuilder.Build(triangle, new(12, 1.5, 1));
        Assert.Contains(new ZocCell(6, 3), closed.Mask.Cells);
        Assert.DoesNotContain(new ZocCell(6, 3), open.Mask.Cells);
        var ring = ZocBuilder.Build([new(.5, .5), new(10.5, .5),
            new(10.5, 10.5), new(.5, 10.5)], new(11, 1.5, 1));
        Assert.Equal(1, ring.GraphComponents);
        Assert.DoesNotContain(new ZocCell(5, 5), ring.Mask.Cells);
    }

    [Fact]
    public void GraphAndRasterConnectivity_AreDistinct()
    {
        var region = ZocBuilder.Build([new(.5, .5), new(5.5, .5)], new(4, 3, 1));
        Assert.Equal(2, region.GraphComponents);
        Assert.Equal(1, region.Mask.Measure().MaskComponents);
    }

    [Fact]
    public void NegativeCoordinatesAndInputOrder_PreserveMask()
    {
        ZocPoint[] points = [new(-12.5, -6.5), new(-3.5, -6.5), new(-7.5, -.5)];
        var profile = new ZocProfile(12, 2, 1);
        var a = ZocBuilder.Build(points, profile);
        var b = ZocBuilder.Build(points.Reverse().ToArray(), profile);
        Assert.Contains(new ZocCell(-13, -7), a.Mask.Cells);
        Assert.True(a.Mask.Cells.SetEquals(b.Mask.Cells));
        Assert.Equal(a.GraphComponents, b.GraphComponents);
    }

    [Fact]
    public void InvalidInput_RejectsAtBuilderEntry()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ZocBuilder.Build([], new(1, 1, 0)));
        Assert.Throws<ArgumentException>(() => ZocBuilder.Build([new(double.NaN, 0)], new(1, 1, 1)));
    }
}