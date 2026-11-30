using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A03A04
{
    private static XyvDocument Doc(string content) => XyvDocument.ParsePreview(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 200 100'><rect id='body' x='20' y='20' width='60' height='40' fill='#2078da' opacity='1'>{content}</rect></svg>");
    private static string? Value(XyvPlayback playback, double time, string attribute) =>
        (string?)XElement.Parse(playback.EvaluateSvg(time)).Elements().Single().Attribute(attribute);

    [Fact]
    public void LinearOpacityAndRepeatAndRemove()
    {
        var p = Doc("<animate attributeName='opacity' values='1;0;1' dur='2s' repeatCount='2'/>").CreatePlayback();
        Assert.Equal(1, p.TrackCount); Assert.Empty(p.Diagnostics); Assert.Equal(4d, p.Duration);
        Assert.Equal("0.5", Value(p, .5, "opacity")); Assert.Equal("0", Value(p, 1, "opacity"));
        Assert.Equal("0.5", Value(p, 2.5, "opacity")); Assert.Equal("1", Value(p, 4, "opacity"));
    }

    [Fact]
    public void TranslationChangesRealMeshAndPreservesSourceAndHistory()
    {
        var doc = Doc("<animateTransform attributeName='transform' type='translate' from='0 0' to='80 0' dur='2s' fill='freeze'/>");
        string source = doc.Svg; bool undo = doc.CanUndo; var p = doc.CreatePlayback();
        Assert.Equal("translate(40 0)", Value(p, 1, "transform"));
        var evaluated = XyvDocument.ParsePreview(p.EvaluateSvg(1));
        Assert.Equal(doc.LayerBounds(0)!.Value.Left + 40, evaluated.LayerBounds(0)!.Value.Left, 4);
        Assert.Equal("translate(80 0)", Value(p, 3, "transform"));
        Assert.Equal(source, doc.Svg); Assert.Equal(undo, doc.CanUndo); Assert.Single(doc.Animations);
    }

    [Fact]
    public void DiscreteSetAndColorUseExpectedBoundaries()
    {
        var p = Doc("<animate attributeName='fill' values='#000;#fff' dur='2s' fill='freeze'/><set attributeName='opacity' to='0.5' begin='1s' dur='1s'/>").CreatePlayback();
        Assert.Equal("#808080", Value(p, 1, "fill")); Assert.Equal("1", Value(p, .9, "opacity"));
        Assert.Equal("0.5", Value(p, 1, "opacity")); Assert.Equal("1", Value(p, 2, "opacity"));
        Assert.Equal("#ffffff", Value(p, 2, "fill"));
    }

    [Fact]
    public void KeyTimesAndSplineAreUsed()
    {
        var p = Doc("<animate attributeName='opacity' values='0;1;0' keyTimes='0;0.25;1' keySplines='0 0 1 1;0.42 0 1 1' calcMode='spline' dur='4s'/>").CreatePlayback();
        Assert.Equal(1, p.TrackCount); Assert.Equal("1", Value(p, 1, "opacity"));
        Assert.InRange(double.Parse(Value(p, .5, "opacity")!, System.Globalization.CultureInfo.InvariantCulture), .49999, .50001);
        Assert.InRange(double.Parse(Value(p, 2.5, "opacity")!, System.Globalization.CultureInfo.InvariantCulture), .68, .69);
    }

    [Fact]
    public void DiscreteKeyTimesAndIndefiniteRepeat()
    {
        var p = Doc("<animate attributeName='opacity' values='0;0.5;1' calcMode='discrete' keyTimes='0;0.2;0.8' dur='5s' repeatCount='indefinite'/>").CreatePlayback();
        Assert.True(p.HasIndefinite); Assert.Equal(5d, p.Duration);
        Assert.Equal("0", Value(p, .9, "opacity")); Assert.Equal("0.5", Value(p, 1, "opacity"));
        Assert.Equal("1", Value(p, 4, "opacity")); Assert.Equal("0.5", Value(p, 6, "opacity"));
    }

    [Fact]
    public void UnsupportedTrackIsReportedWithoutDroppingSourceOrValidTrack()
    {
        var doc = Doc("<animateMotion dur='2s' path='M0 0 A5 5 0 0 1 10 10'/><animate attributeName='opacity' from='0' to='1' dur='1s'/>");
        var p = doc.CreatePlayback(); Assert.Single(p.Diagnostics); Assert.Equal(1, p.TrackCount);
        Assert.Equal("0.5", Value(p, .5, "opacity")); Assert.Contains("animateMotion", doc.Svg);
        Assert.DoesNotContain("animateMotion", p.EvaluateSvg(.5));
    }
}