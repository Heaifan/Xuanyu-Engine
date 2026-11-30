using Xunit;
using XuanYu.World.Zoc;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_E604AComparison
{
    [Fact]
    public void ExclusiveAndOverlapMasks_PartitionUnionAndExposeContactEdges()
    {
        var profile = new ZocProfile(.1, .49, 1);
        var a = ZocBuilder.Build([new(.5, .5), new(1.5, .5)], profile).Mask;
        var b = ZocBuilder.Build([new(1.5, .5), new(2.5, .5)], profile).Mask;
        var c = ZocComparison.Compare(a, b);
        Assert.Equal(1d, c.FirstOnly.Area);
        Assert.Equal(1d, c.SecondOnly.Area);
        Assert.Equal(1d, c.Overlap.Area);
        Assert.Equal(a.Area, c.FirstOnly.Area + c.Overlap.Area);
        Assert.Equal(b.Area, c.SecondOnly.Area + c.Overlap.Area);
        Assert.Equal(ZocLabel.Empty, c.LabelAt(new(3, 0)));
        var boundaries = c.Boundaries().ToArray();
        Assert.Contains(new ZocBoundaryEdge(new(0, 0), new(1, 0),
            ZocLabel.First, ZocLabel.Overlap), boundaries);
        Assert.Contains(new ZocBoundaryEdge(new(2, 0), new(1, 0),
            ZocLabel.Second, ZocLabel.Overlap), boundaries);
        Assert.Equal(10, boundaries.Length);
    }

    [Fact]
    public void AdjacentMasks_HaveContactWithoutOverlap()
    {
        var p = new ZocProfile(.1, .49, 1);
        var a = ZocBuilder.Build([new(.5, .5)], p).Mask;
        var b = ZocBuilder.Build([new(1.5, .5)], p).Mask;
        var c = ZocComparison.Compare(a, b);
        Assert.Empty(c.Overlap.Cells);
        Assert.Single(c.Boundaries(), e => e.Outside == ZocLabel.Second);
    }

    [Fact]
    public void DifferentCellSizes_CannotBeCompared()
    {
        var a = ZocBuilder.Build([], new(1, 1, 1)).Mask;
        var b = ZocBuilder.Build([], new(1, 1, 2)).Mask;
        Assert.Throws<ArgumentException>(() => ZocComparison.Compare(a, b));
    }
}