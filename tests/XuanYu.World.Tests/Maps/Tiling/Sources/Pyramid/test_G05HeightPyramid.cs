using Xunit;
using XuanYu.World.Maps;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G05HeightPyramid
{
    [Fact]
    public void DerivedLevels_PreserveOriginalSamplesAndSharedEdges()
    {
        using var west = new G02BHgtFixture("N24E120");
        using var east = new G02BHgtFixture("N24E121");
        west.SetHeight(3600, 0, -43);
        east.SetHeight(0, 0, -43);
        east.SetHeight(3600, 3600, 3867);
        east.SetHeight(60, 120, 725);
        east.SetHeight(120, 60, short.MinValue);
        east.SetHeight(12, 24, 345);
        west.SetHeight(3600, 1800, 555);
        east.SetHeight(0, 1800, 555);
        NasademTile left = west.Load(), right = east.Load();
        var far = NasademOverviewBuilder.Build(right, NasademOverviewLevel.Far);
        var middle = NasademOverviewBuilder.Build(right, NasademOverviewLevel.Middle);
        Assert.Equal(61, far.Side);
        Assert.Equal(301, middle.Side);
        Assert.Equal(7442L, far.SampleBytes);
        Assert.Equal(181202L, middle.SampleBytes);
        Assert.Equal((short)-43, far.HeightAt(0, 0));
        Assert.Equal((short)3867, middle.HeightAt(300, 300));
        Assert.Equal((short)725, far.HeightAt(1, 2));
        Assert.Equal(far.HeightAt(1, 2), middle.HeightAt(5, 10));
        Assert.Null(far.HeightAt(2, 1));
        Assert.Null(middle.HeightAt(10, 5));
        Assert.Equal((short)345, middle.HeightAt(1, 2));
        Assert.Equal((short)345, right.HeightAt(12, 24));
        CheckEdge(NasademOverviewBuilder.Build(left, NasademOverviewLevel.Far), far);
        CheckEdge(NasademOverviewBuilder.Build(left, NasademOverviewLevel.Middle), middle);
    }

    private static void CheckEdge(NasademOverviewGrid west, NasademOverviewGrid east)
    {
        Assert.Equal(west.Side, east.Side);
        int side = east.Side;
        Assert.Equal((short)555, west.HeightAt(side - 1, side / 2));
        for (int row = 0; row < side; row++)
            Assert.Equal(west.HeightAt(side - 1, row), east.HeightAt(0, row));
    }
}