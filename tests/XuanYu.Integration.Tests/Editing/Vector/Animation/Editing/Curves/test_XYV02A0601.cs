using System.Globalization;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0601
{
    private static XyvDocument Doc(string animation, string element = "rect width='30' height='20'")
    {
        string tag = element.Split(' ')[0];
        return XyvDocument.ParsePreview($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><{element}>{animation}</{tag}></svg>");
    }
    [Theory]
    [InlineData("linear", "")]
    [InlineData("spline", "keySplines='0.8 0.1 0.9 0.3'")]
    public void CurveMatchesActualSampler(string mode, string spline)
    {
        var p = Doc($"<animate attributeName='opacity' values='0;1' begin='2s' dur='4s' calcMode='{mode}' {spline} fill='freeze'/>").CreatePlayback();
        var curve = Assert.Single(p.GetCurves(0)); Assert.Empty(p.Diagnostics);
        Assert.Equal(new[] { 2d, 6d }, curve.Keys.Select(k => k.Seconds).ToArray());
        foreach (var point in curve.Points)
            Assert.Equal(double.Parse(p.SampleChannel(0, point.Seconds)!, CultureInfo.InvariantCulture), point.Value, 9);
        if (mode == "spline") Assert.True(curve.Points[32].Value < .4);
    }
    [Fact]
    public void DiscreteAndFractionalRepeatDoNotInventKeys()
    {
        var p = Doc("<animate attributeName='opacity' values='0;0.5;1' keyTimes='0;0.2;0.8' calcMode='discrete' dur='5s' repeatCount='0.5'/>").CreatePlayback();
        var curve = Assert.Single(p.GetCurves(0));
        Assert.Equal(new[] { new XyvCurvePoint(0, 0), new XyvCurvePoint(1, 0), new XyvCurvePoint(1, .5), new XyvCurvePoint(2.5, .5) }, curve.Points.ToArray());
        Assert.Equal(p.Channels[0].KeySeconds.ToArray(), curve.Keys.Select(k => k.Seconds).ToArray());
    }
    [Fact]
    public void EventTrackUsesFirstActivationAndRetainsSourceIndex()
    {
        var p = Doc("<set id='seed' attributeName='opacity' to='1' begin='1s' dur='2s'/><animate attributeName='x' values='0;10' begin='seed.end+1s' dur='2s'/>").CreatePlayback();
        Assert.Empty(p.Diagnostics);
        var curve = Assert.Single(p.GetCurves(1)); Assert.Equal(4d, curve.Keys[0].Seconds);
        Assert.Equal(6d, curve.Keys[1].Seconds); Assert.Equal("5", p.SampleChannel(1, 5));
    }
    [Fact]
    public void TransformAndColorExposeNativeComponents()
    {
        var p = Doc("<animateTransform attributeName='transform' type='translate' values='1 2;5 8' dur='2s'/><animate attributeName='fill' values='#102030;#405060' dur='2s'/>").CreatePlayback();
        var xy = p.GetCurves(0); Assert.Equal(new[] { "X", "Y" }, xy.Select(s => s.Name).ToArray());
        Assert.Equal(8d, xy[1].Keys[1].Value);
        var rgb = p.GetCurves(1); Assert.Equal(new[] { "R", "G", "B" }, rgb.Select(s => s.Name).ToArray());
        Assert.Equal(96d, rgb[2].Keys[1].Value);
    }
    [Fact]
    public void MotionAndMorphExposeProgressAndDoNotEditSource()
    {
        var d = Doc("<animate attributeName='d' values='M0 0 L10 0;M0 0 L20 0' dur='2s'/><animateMotion path='M0 0 L20 0' dur='2s'/>", "path d='M0 0 L10 0 L0 10 Z'");
        string before = d.Svg; var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        var morph = Assert.Single(p.GetCurves(0)); Assert.Equal("形变进度", morph.Name);
        var motion = Assert.Single(p.GetCurves(1)); Assert.Equal("路径进度", motion.Name);
        Assert.Equal(1d, morph.Keys[1].Value); Assert.Equal(1d, motion.Keys[1].Value);
        Assert.Equal(before, d.Svg);
    }
    [Fact]
    public void VisibilityAndSetUseNativeDiscreteCodes()
    {
        var p = Doc("<animate attributeName='visibility' values='visible;hidden;collapse' dur='3s' calcMode='discrete'/><set attributeName='opacity' to='0.5' dur='2s'/>").CreatePlayback();
        Assert.Empty(p.Diagnostics);
        var visibility = Assert.Single(p.GetCurves(0));
        Assert.Equal(new[] { 0d, 1d, 2d }, visibility.Keys.Select(k => k.Value).ToArray());
        Assert.Equal("hidden", p.SampleChannel(0, 1));
        var set = Assert.Single(p.GetCurves(1)); Assert.Single(set.Keys);
        Assert.Equal(new[] { new XyvCurvePoint(0, .5), new XyvCurvePoint(2, .5) }, set.Points.ToArray());
    }
    [Fact]
    public void HistoryRebuildsCurvesWithoutMutatingOldPlayback()
    {
        var d = Doc("<animate attributeName='opacity' values='0;1' dur='2s'/>");
        var initial = d.CreatePlayback(); Assert.True(d.SetAnimationKeyValue(0, 1, "0.5"));
        Assert.Equal(.5, Assert.Single(d.CreatePlayback().GetCurves(0)).Keys[1].Value);
        Assert.Equal(1d, Assert.Single(initial.GetCurves(0)).Keys[1].Value);
        d.Undo(); Assert.Equal(1d, Assert.Single(d.CreatePlayback().GetCurves(0)).Keys[1].Value);
        d.Redo(); Assert.Equal(.5, Assert.Single(d.CreatePlayback().GetCurves(0)).Keys[1].Value);
    }
}