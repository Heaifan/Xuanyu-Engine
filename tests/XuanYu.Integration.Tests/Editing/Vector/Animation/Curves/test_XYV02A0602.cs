using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0602
{
    private static XyvDocument Doc(string animation, string element = "rect width='30' height='20'") =>
        XyvDocument.ParsePreview($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><{element}>{animation}</{element.Split(' ')[0]}></svg>");
    [Fact]
    public void DragEditsTimeAndOneComponentInSingleUndo()
    {
        var d = Doc("<animateTransform attributeName='transform' type='translate' values='0 1;2 3;4 5' dur='4s' keyTimes='0;0.5;1'/>");
        string before = d.Svg; Assert.True(d.EditAnimationCurveKey(0, 1, 1, 3, 8));
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        Assert.Equal(3d, p.Channels[0].KeySeconds[1], 9);
        Assert.Equal("translate(2 8)", p.Channels[0].KeyValues[1]);
        Assert.Equal("translate(2 8)", p.SampleChannel(0, 3));
        string after = d.Svg; d.Undo(); Assert.Equal(before, d.Svg); d.Redo(); Assert.Equal(after, d.Svg);
    }
    [Fact]
    public void PreviewMatchesCommitAndDoesNotMutateDocument()
    {
        var d = Doc("<animate attributeName='opacity' values='0;0.5;1' dur='4s' calcMode='spline' keySplines='0.2 0.1 0.8 0.9;0.1 0.2 0.9 0.8'/>");
        string before = d.Svg; var p = d.CreatePlayback(); var limits = p.GetCurveKeyLimits(0, 0, 1);
        var target = limits.Constrain(2.5, .7);
        var curve = Assert.Single(p.PreviewCurveKey(0, 0, 1, limits, target));
        Assert.Equal(before, d.Svg); Assert.False(d.CanUndo);
        Assert.True(d.EditAnimationCurveKey(0, 0, 1, target.Seconds, target.Value));
        var actual = Assert.Single(d.CreatePlayback().GetCurves(0));
        Assert.Equal(curve.Points.ToArray(), actual.Points.ToArray());
    }
    [Fact]
    public void FixedEndpointCanChangeValueButNotTime()
    {
        var d = Doc("<animate attributeName='opacity' values='0;1' dur='2s'/>");
        Assert.True(d.EditAnimationCurveKey(0, 0, 0, 1, .3));
        Assert.Equal(new XyvCurvePoint(0, .3), Assert.Single(d.CreatePlayback().GetCurves(0)).Keys[0]);
        Assert.False(d.EditAnimationCurveKey(0, 0, 0, 1, .3));
    }
    [Fact]
    public void InteriorCannotCrossNeighborAndOpacityIsClamped()
    {
        var d = Doc("<animate attributeName='opacity' values='0;0.5;1' dur='4s'/>");
        Assert.True(d.EditAnimationCurveKey(0, 0, 1, 10, 2));
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        var key = Assert.Single(p.GetCurves(0)).Keys[1];
        Assert.True(key.Seconds > 2 && key.Seconds < 4); Assert.Equal(1d, key.Value);
    }
    [Fact]
    public void ColorComponentIsRoundedWithoutChangingOtherComponents()
    {
        var d = Doc("<animate attributeName='fill' values='#102030;#405060' dur='2s'/>");
        Assert.True(d.EditAnimationCurveKey(0, 1, 0, 0, 100.4));
        Assert.Equal("#106430", d.CreatePlayback().Channels[0].KeyValues[0]);
    }
    [Fact]
    public void MorphProgressAndPacedMotionCannotInventNativeValues()
    {
        var d = Doc("<animate attributeName='d' values='M0 0 L10 0;M0 0 L20 0' dur='2s'/><animateMotion path='M0 0 L20 0' dur='2s'/>", "path d='M0 0 L10 0 L0 10 Z'");
        string before = d.Svg;
        Assert.False(d.EditAnimationCurveKey(0, 0, 0, 1, .5));
        Assert.False(d.EditAnimationCurveKey(1, 0, 1, 1, .5)); Assert.Equal(before, d.Svg);
    }
    [Fact]
    public void EventStartAndFractionalRepeatKeepNativeTiming()
    {
        var d = Doc("<set id='seed' attributeName='opacity' to='1' begin='1s' dur='2s'/><animate attributeName='x' values='0;5;10' begin='seed.end+1s' dur='4s' repeatCount='0.75'/>");
        Assert.True(d.EditAnimationCurveKey(1, 0, 1, 9, 8));
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        Assert.Equal(4d, p.Channels[1].Begin); Assert.Equal(7d, p.Channels[1].KeySeconds[1], 9);
        Assert.Equal("8", p.Channels[1].KeyValues[1]);
        Assert.Contains("seed.end+1s", d.Svg);
    }
}