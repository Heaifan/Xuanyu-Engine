using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A05
{
    private static string Svg(string body) => $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect id='body' width='50' height='50' opacity='1'>{body}</rect></svg>";

    [Fact]
    public void ChannelsUseActualKeyTimesAndSourceOrder()
    {
        var doc = XyvDocument.ParsePreview(Svg("<animateMotion dur='2s' path='M0 0 A5 5 0 0 1 10 10'/><animate attributeName='opacity' values='1;0;1' keyTimes='0;0.25;1' begin='1s' dur='4s' repeatCount='2'/><set attributeName='opacity' to='0.5' dur='1s'/>"));
        var playback = doc.CreatePlayback();
        Assert.Single(playback.Diagnostics); Assert.Equal(2, playback.Channels.Count);
        var track = playback.Channels[0]; Assert.Equal(1, track.SourceIndex);
        Assert.Equal("body", track.Target); Assert.Equal("opacity", track.Attribute);
        Assert.Equal(new double[] { 1, 2, 5 }, track.KeySeconds.ToArray());
        Assert.Equal(new[] { "1", "0", "1" }, track.KeyValues.ToArray());
        Assert.Equal("linear", track.Interpolation); Assert.Equal(5d, track.CycleEnd); Assert.Equal(9d, track.End);
        Assert.Equal(2, playback.Channels[1].SourceIndex);
    }

    [Fact]
    public void SourceEditAndHistoryRebuildTimelineWithoutMutatingOriginalPlayback()
    {
        string first = Svg("<animate attributeName='opacity' values='0;1;0' dur='2s'/>");
        var doc = XyvDocument.ParsePreview(first); var initial = doc.CreatePlayback();
        doc.ApplySource(first.Replace("2s", "4s"));
        Assert.Equal(new double[] { 0, 2, 4 }, doc.CreatePlayback().Channels.Single().KeySeconds.ToArray());
        Assert.Equal(new double[] { 0, 1, 2 }, initial.Channels.Single().KeySeconds.ToArray());
        doc.Undo(); Assert.Equal(2d, doc.CreatePlayback().Duration);
        doc.Redo(); Assert.Equal(4d, doc.CreatePlayback().Duration);
    }

    [Fact]
    public void DiscreteAndPartialRepeatShowOnlyReachableKeys()
    {
        var doc = XyvDocument.ParsePreview(Svg("<animate attributeName='opacity' values='0;0.5;1' keyTimes='0;0.2;0.8' calcMode='discrete' dur='5s' repeatCount='0.5'/>"));
        var playback = doc.CreatePlayback(); var track = Assert.Single(playback.Channels);
        Assert.Equal(new double[] { 0, 1 }, track.KeySeconds.ToArray());
        Assert.Equal(2.5, track.End);
    }
}