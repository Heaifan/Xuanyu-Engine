using Xunit;
using XuanYu.Editor.TerrainEditing;

namespace XuanYu.World.Tests;

public sealed class test_E5M03B04ASettling
{
    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(0.5f, 1f)]
    public void OneDrop_SpreadsTerminalLoadOnFlatFoot(float sx, float sy)
    {
        const int w = 9, h = 9;
        var before = Enumerable.Range(0, w * h).Select(i => i % w < 4 ? 10f : 0f).ToArray();
        int tested = 0;
        for (int seed = 0; seed < 64; seed++)
        {
            var after = (float[])before.Clone();
            var result = TerrainRainErosion.Apply(after, w, sx, sy, 1, 0.5f, seed);
            if (result.MovingSteps != 1 || result.MaxCutMeters == 0f) continue;
            tested++;
            int receiving = Enumerable.Range(0, after.Length)
                .Count(i => before[i] == 0f && after[i] > 0f);
            Assert.True(receiving > 4, $"种子={seed}，接收点={receiving}");
            Assert.InRange(Math.Abs(result.CutVolumeCubicMeters - result.FillVolumeCubicMeters), 0d, 0.0001d);
            for (int i = 0; i < after.Length; i++)
            {
                if (i % w < 4) Assert.True(after[i] <= before[i]);
                if (i % w == 0 || i % w == w - 1 || i / w == 0 || i / w == h - 1)
                    Assert.Equal(before[i], after[i]);
            }
        }
        Assert.True(tested > 0, "必须实际覆盖至少一个有载沙的单步雨滴");
    }
}