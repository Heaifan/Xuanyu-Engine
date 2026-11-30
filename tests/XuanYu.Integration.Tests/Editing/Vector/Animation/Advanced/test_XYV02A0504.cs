using System.Globalization;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0504
{
    private static XyvDocument Doc(string animation, string element = "rect", string geometry = "width='30' height='20'") =>
        XyvDocument.ParsePreview($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 200 100'><{element} {geometry}>{animation}</{element}></svg>");
    private static XElement Frame(XyvPlayback p, double t) => XElement.Parse(p.EvaluateSvg(t)).Elements().Single();
    private static string? Value(XyvPlayback p, double t, string name) => (string?)Frame(p, t).Attribute(name);

    [Fact]
    public void VisibilityUsesDiscreteKeysAndNativeText()
    {
        var d = Doc("<animate attributeName='visibility' values='hidden;visible;hidden' keyTimes='0;0.25;0.75' calcMode='discrete' dur='4s' repeatCount='indefinite'/>");
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        Assert.Equal("hidden", Value(p, .99, "visibility")); Assert.Equal("visible", Value(p, 1, "visibility"));
        Assert.Equal("hidden", Value(p, 3, "visibility")); Assert.Equal("visible", Value(p, 5, "visibility"));
        Assert.Equal(new[] { "hidden", "visible", "hidden" }, p.Channels.Single().KeyValues.ToArray());
        Assert.True(d.SetAnimationKeyValue(0, 1, "collapse")); Assert.Equal("collapse", Value(d.CreatePlayback(), 1, "visibility"));
        d.Undo(); Assert.Equal("visible", Value(d.CreatePlayback(), 1, "visibility"));
    }

    [Fact]
    public void PathMorphInterpolatesAndKeepsNativeSvgHistory()
    {
        var d = Doc("<animate attributeName='d' values='M 0 0 C 10 0 20 10 30 10 L 0 10 Z;M 0 0 C 20 0 40 20 60 20 L 0 20 Z' dur='2s' fill='freeze'/>", "path", "d='M 0 0 C 10 0 20 10 30 10 L 0 10 Z'");
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        string expected = "M 0 0 C 15 0 30 15 45 15 L 0 15 Z";
        Assert.Equal(expected, Value(p, 1, "d")); Assert.Equal(expected, p.SampleChannel(0, 1));
        Assert.True(d.InsertAnimationKey(0, 1)); Assert.Equal(expected, d.CreatePlayback().Channels.Single().KeyValues[1]);
        d.Undo(); Assert.Equal(2, d.CreatePlayback().Channels.Single().KeySeconds.Count);
        string before = d.Svg;
        Assert.Throws<InvalidDataException>(() => d.SetAnimationKeyValue(0, 1, "M 0 0 L 1 1 Z")); Assert.Equal(before, d.Svg);
    }

    [Fact]
    public void IncompatibleMorphReportsDiagnosticWithoutRemovingSource()
    {
        var d = Doc("<animate attributeName='d' values='M0 0 L20 20;M0 0 Q10 20 20 20' dur='2s'/>", "path", "d='M0 0 L20 20 L0 20 Z'");
        var p = d.CreatePlayback(); Assert.Single(p.Diagnostics); Assert.Equal(0, p.TrackCount); Assert.Single(d.Animations);
    }

    [Fact]
    public void PacedLineAddsMotionAfterBaseTransformAndPreservesSource()
    {
        var d = Doc("<animateMotion path='M0 0 L20 0' dur='2s' rotate='auto' fill='freeze'/>", geometry: "width='30' height='20' transform='translate(10 5)'");
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics); string original = d.Svg;
        Assert.Equal("translate(10 5) translate(10 0) rotate(0)", Value(p, 1, "transform"));
        Assert.Equal("translate(10 5) translate(20 0) rotate(0)", Value(p, 3, "transform"));
        Assert.Equal(original, d.Svg);
        Assert.Throws<InvalidDataException>(() => d.SetAnimationKeyValue(0, 1, "0.5")); Assert.Equal(original, d.Svg);
    }

    [Fact]
    public void QuadraticSplineHonorsKeyPointsAndWritesProgressNotPath()
    {
        var d = Doc("<animateMotion path='M0 0 Q50 50 100 0' dur='4s' rotate='auto' calcMode='spline' keyPoints='0;0;1;1' keyTimes='0;0.25;0.75;1' keySplines='0 0 1 1;0 0 1 1;0 0 1 1' repeatCount='indefinite'/>");
        var p = d.CreatePlayback(); Assert.Empty(p.Diagnostics);
        Assert.Equal("0", p.SampleChannel(0, .5));
        Assert.InRange(double.Parse(p.SampleChannel(0, 2)!, CultureInfo.InvariantCulture), .49999, .50001);
        var mid = XyvDocument.ParsePreview(p.EvaluateSvg(2));
        var bounds = mid.LayerBounds(0)!.Value;
        Assert.InRange(bounds.Left, 49.99, 50.01); Assert.InRange(bounds.Top, 24.99, 25.01);
        Assert.True(d.SetAnimationKeyValue(0, 1, "0.2"));
        Assert.Equal(.2, double.Parse(d.CreatePlayback().Channels.Single().KeyValues[1], CultureInfo.InvariantCulture));
        Assert.Contains("path=\"M0 0 Q50 50 100 0\"", d.Svg); Assert.DoesNotContain("values=", d.Svg);
        d.Undo(); Assert.Equal("0", d.CreatePlayback().Channels.Single().KeyValues[1]);
    }

    [Fact]
    public void MotionAndOrdinaryTransformRemainIndependent()
    {
        var p = Doc("<animateMotion path='M0 0 L20 0' dur='2s'/><animateTransform attributeName='transform' type='scale' values='1;2' dur='2s'/>").CreatePlayback();
        Assert.Empty(p.Diagnostics);
        Assert.Equal("scale(1.5) translate(10 0) rotate(0)", Value(p, 1, "transform"));
        Assert.Equal(new[] { "motion", "transform" }, p.Channels.Select(c => c.Attribute).ToArray());
    }

    [Fact]
    public void EventTimingStillReportsUnsupported()
    {
        var p = Doc("<animateMotion path='M0 0 L20 0' begin='1s; wait.end+1s' dur='1s'/>").CreatePlayback();
        Assert.Single(p.Diagnostics); Assert.Equal(0, p.TrackCount);
    }
}