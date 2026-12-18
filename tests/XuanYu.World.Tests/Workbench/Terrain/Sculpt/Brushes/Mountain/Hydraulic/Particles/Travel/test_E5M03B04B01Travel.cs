using Xunit;
using XuanYu.Editor.TerrainEditing;

namespace XuanYu.World.Tests;

public sealed class test_E5M03B04B01Travel
{
    [Theory]
    [InlineData(0.5f, 1f)]
    [InlineData(0.25f, 0.5f)]
    public void FineGrid_LongTravelUsesMoreStepsAndConserves(float sx, float sy)
    {
        const int w = 321, h = 17, count = 64;
        var before = Enumerable.Range(0, w * h).Select(i => 20f - i % w * sx * 0.4f).ToArray();
        var shortRun = (float[])before.Clone();
        var longRun = (float[])before.Clone();
        var repeat = (float[])before.Clone();
        var a = TerrainRainErosion.Apply(shortRun, w, sx, sy, count, 0.001f, 17, 34f * sx);
        var b = TerrainRainErosion.Apply(longRun, w, sx, sy, count, 0.001f, 17);
        var c = TerrainRainErosion.Apply(repeat, w, sx, sy, count, 0.001f, 17);
        Assert.True(a.MovingSteps > 0);
        Assert.InRange(a.MovingSteps, 1, count * 34);
        Assert.True(b.MovingSteps > a.MovingSteps);
        Assert.InRange(b.MovingSteps, 1, count * TerrainRainErosion.MaxMovingSteps);
        Assert.Equal(b, c); Assert.Equal(longRun, repeat);
        Assert.All(longRun, z => Assert.True(float.IsFinite(z)));
        Assert.Contains(longRun.Zip(before), p => p.First < p.Second);
        Assert.Contains(longRun.Zip(before), p => p.First > p.Second);
        Assert.InRange(Math.Abs(longRun.Sum(z => (double)z) - before.Sum(z => (double)z)) * sx * sy,
            0d, 0.05d * sx * sy);
        for (int i = 0; i < longRun.Length; i++)
            if (i % w == 0 || i % w == w - 1 || i < w || i >= longRun.Length - w)
                Assert.Equal(before[i], longRun[i]);
    }

    [Fact]
    public void TravelBudget_RejectsInvalidAndCapsFineGridWork()
    {
        const int w = 321, h = 9;
        var heights = Enumerable.Range(0, w * h).Select(i => 30f - i % w * 0.02f).ToArray();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TerrainRainErosion.Apply(heights, w, 0.1f, 0.1f, 1, 0.5f, 17, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TerrainRainErosion.Apply(heights, w, 0.1f, 0.1f, 1, 0.5f, 17, 0f));
        var a = TerrainRainErosion.Apply(heights, w, 0.1f, 0.1f, 64, 0.001f, 17);
        Assert.InRange(a.MovingSteps, 1, 64 * TerrainRainErosion.MaxMovingSteps);
    }
}