using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0505
{
    private static XyvDocument Doc(string body) => XyvDocument.ParsePreview(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='20' height='20' opacity='1' fill='#000000'>{body}</rect></svg>");
    private static string? Value(XyvPlayback p, double time, string attribute) =>
        (string?)XElement.Parse(p.EvaluateSvg(time)).Elements().Single().Attribute(attribute);

    [Fact]
    public void SeededCycleWorksAcrossCyclesAndRandomSeek()
    {
        var d = Doc("<set id='rest' attributeName='fill' to='#ffee88' begin='hot.end' dur='2s' fill='freeze'/><set id='hot' attributeName='fill' to='#ffffff' begin='1s;rest.end+1s' dur='1s'/>");
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics); Assert.Equal(2, p.TrackCount);
        Assert.Equal(4d, p.Duration); Assert.True(p.HasIndefinite);
        Assert.Equal(2d, p.Channels[0].Begin); Assert.Equal(1d, p.Channels[1].Begin);
        Assert.Equal("#ffffff", Value(p, 5.5, "fill")); Assert.Equal("#ffee88", Value(p, 6, "fill"));
        Assert.Equal("#000000", Value(p, 0, "fill")); Assert.Equal("#ffffff", Value(p, 1, "fill"));
        Assert.Equal("#ffee88", Value(p, 2, "fill")); Assert.Equal("#ffee88", Value(p, 4.5, "fill"));
        Assert.Equal("#ffffff", Value(p, 5.5, "fill"));
    }
    [Fact]
    public void MotionEndTriggersWaitAndRestarts()
    {
        var p = Doc("<animateMotion id='move' path='M0 0 L20 0' begin='1s;wait.end+1s' dur='2s'/><set id='wait' attributeName='visibility' to='visible' begin='move.end' dur='1s'/>").CreatePlayback();
        Assert.Empty(p.Diagnostics); Assert.Equal(4d, p.Duration);
        Assert.Equal("translate(10 0) rotate(0)", Value(p, 2, "transform")); Assert.Null(Value(p, 3, "transform"));
        Assert.Equal("visible", Value(p, 3, "visibility")); Assert.Null(Value(p, 4, "visibility"));
        Assert.Equal("translate(10 0) rotate(0)", Value(p, 6, "transform"));
    }
    [Fact]
    public void RestartCancelsOldEndAndFiniteRepeatDelaysEnd()
    {
        var p = Doc("<animate id='a' attributeName='opacity' values='0;1' begin='0s;1s' dur='2s' repeatCount='2'/><set attributeName='visibility' to='hidden' begin='a.end' dur='1s'/>").CreatePlayback();
        Assert.Empty(p.Diagnostics); Assert.Equal(6d, p.Duration); Assert.Equal(5d, p.Channels[1].Begin);
        Assert.Null(Value(p, 4, "visibility")); Assert.Equal("hidden", Value(p, 5, "visibility"));
        Assert.Null(Value(p, 6, "visibility")); Assert.Equal("0.5", Value(p, 2, "opacity"));
    }
    [Fact]
    public void UnseededCycleAndMissingDependencyDoNotRemoveValidTrack()
    {
        var p = Doc("<set id='a' attributeName='visibility' to='hidden' begin='b.end' dur='1s'/><set id='b' attributeName='visibility' to='visible' begin='a.end' dur='1s'/><set attributeName='opacity' to='0.3' begin='missing.end' dur='1s'/><animate attributeName='opacity' values='0;1' dur='2s'/>").CreatePlayback();
        Assert.Equal(3, p.Diagnostics.Count); Assert.Equal(1, p.TrackCount);
        Assert.Equal("0.5", Value(p, 1, "opacity"));
    }
    [Fact]
    public void EditEventSetPreservesBeginAndSupportsUndo()
    {
        var d = Doc("<set id='a' attributeName='opacity' to='0.5' begin='1s' dur='1s'/><set attributeName='fill' to='#ffffff' begin='a.end' dur='1s'/>");
        string source = d.Svg;
        Assert.True(d.SetAnimationKeyValue(1, 0, "#ff0000"));
        Assert.Contains("begin=\"a.end\"", d.Svg); Assert.Equal("#ff0000", Value(d.CreatePlayback(), 2, "fill"));
        d.Undo(); Assert.Equal(source, d.Svg); Assert.Equal("#ffffff", Value(d.CreatePlayback(), 2, "fill"));
    }
    [Fact]
    public void MultipleClockStartsAndSourcePriority()
    {
        var p = Doc("<set attributeName='fill' to='#ffffff' begin='1s;4s' dur='1s' fill='freeze'/><set attributeName='fill' to='#ff0000' begin='2s' dur='1s' fill='freeze'/>").CreatePlayback();
        Assert.Empty(p.Diagnostics); Assert.Equal(5d, p.Duration); Assert.Equal("#ff0000", Value(p, 3, "fill"));
        Assert.Equal("#ffffff", Value(p, 4, "fill"));
    }
}