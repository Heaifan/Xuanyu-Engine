using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A08TimeInput
{
    [Theory]
    [InlineData("1.2", 1.2)]
    [InlineData("-1", 0)]
    [InlineData("4", 2)]
    public void ParsesSecondsAndClampsToDocument(string text, double expected)
    {
        Assert.True(XyvTimeInput.TryParse(text, 2, out double seconds));
        Assert.Equal(expected, seconds);
    }
    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("bad")]
    public void RejectsInvalidSeconds(string text) => Assert.False(XyvTimeInput.TryParse(text, 2, out _));
    [Fact]
    public void SnapMovesRealKeyAndKeepsUndo()
    {
        var doc = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='50' height='50' fill='#abcdef'><animate attributeName='opacity' values='1;0.5;0' keyTimes='0;0.4;1' dur='2s'/></rect></svg>");
        var channel = doc.CreatePlayback().Channels.Single();
        double target = XyvTimeInput.Snap(0.999, true, .01, [0, .5, 1, 1.5, 2], []);
        Assert.Equal(1d, target); Assert.Equal(0.999, XyvTimeInput.Snap(0.999, false, .01, [1], []));
        Assert.True(doc.MoveAnimationKeys(0, [1], target - channel.KeySeconds[1]));
        Assert.Equal(1d, doc.CreatePlayback().Channels.Single().KeySeconds[1], 10);
        doc.Undo(); Assert.Equal(0.8, doc.CreatePlayback().Channels.Single().KeySeconds[1], 10);
    }
}