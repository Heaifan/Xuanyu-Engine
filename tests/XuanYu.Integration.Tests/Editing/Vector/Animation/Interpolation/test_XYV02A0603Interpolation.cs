using System.Globalization;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0603Interpolation
{
    private static XyvDocument Doc(string attributes = "") => XyvDocument.ParsePreview(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='50' height='50' fill='#abcdef' opacity='1'><animate attributeName='opacity' values='0;1;0' dur='4s' fill='freeze' {attributes}/></rect></svg>");
    private static double Sample(XyvDocument doc, double seconds) => double.Parse(
        XElement.Parse(doc.CreatePlayback().EvaluateSvg(seconds)).Descendants().Single(n => n.Name.LocalName == "rect").Attribute("opacity")!.Value,
        CultureInfo.InvariantCulture);

    [Fact]
    public void ModeSwitchPreservesTimesAndChangesRealEvaluation()
    {
        var doc = Doc();
        Assert.Equal(.5, Sample(doc, 1), 6);
        Assert.True(doc.SetAnimationInterpolation(0, "discrete"));
        Assert.Equal(0d, Sample(doc, 1));
        Assert.Equal(new[] { 0d, .5, 1d }, doc.GetAnimationInterpolation(0).Times.ToArray());
        Assert.True(doc.SetAnimationInterpolation(0, "linear"));
        Assert.Equal(.5, Sample(doc, 1), 6);
        Assert.Empty(doc.CreatePlayback().Diagnostics);
    }

    [Fact]
    public void SplineChangesOnlySelectedSegmentAndEvaluates()
    {
        var doc = Doc();
        Assert.True(doc.SetAnimationSpline(0, 0, XyvDocument.Spline.EaseIn));
        var state = doc.GetAnimationInterpolation(0);
        Assert.Equal("spline", state.Mode);
        Assert.Equal(XyvDocument.Spline.EaseIn, state.Splines[0]);
        Assert.Equal(XyvDocument.Spline.Linear, state.Splines[1]);
        Assert.InRange(Sample(doc, 1), .31, .32);
        Assert.Equal(.5, Sample(doc, 3), 6);
        Assert.Empty(doc.CreatePlayback().Diagnostics);
    }

    [Fact]
    public void ImportedSplinesArePreservedAndHistoryIsAtomic()
    {
        var doc = Doc("calcMode='spline' keySplines='0.3 0 0.7 1;0 0 1 1'");
        string before = doc.Svg;
        var first = doc.GetAnimationInterpolation(0).Splines[0];
        Assert.True(doc.SetAnimationSpline(0, 1, XyvDocument.Spline.EaseOut));
        string after = doc.Svg;
        Assert.Equal(first, doc.GetAnimationInterpolation(0).Splines[0]);
        doc.Undo(); Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
        doc.Redo(); Assert.Equal(after, doc.Svg);
        Assert.False(doc.SetAnimationSpline(0, 1, XyvDocument.Spline.EaseOut));
    }

    [Fact]
    public void SwitchingAwayFromSplineRemovesNativeAttribute()
    {
        var doc = Doc("calcMode='spline' keySplines='0 0 1 1;0 0 1 1'");
        Assert.True(doc.SetAnimationInterpolation(0, "linear"));
        Assert.DoesNotContain("keySplines", doc.Svg);
        Assert.Empty(doc.GetAnimationInterpolation(0).Splines);
        Assert.False(doc.SetAnimationInterpolation(0, "linear"));
    }

    [Fact]
    public void DiscreteToContinuousMovesOnlyFinalTimeToCycleEnd()
    {
        var doc = Doc("calcMode='discrete' keyTimes='0;0.2;0.8'");
        Assert.True(doc.SetAnimationInterpolation(0, "spline"));
        Assert.Equal(new[] { 0d, .2, 1d }, doc.GetAnimationInterpolation(0).Times.ToArray());
        Assert.Empty(doc.CreatePlayback().Diagnostics);
    }

    [Fact]
    public void InvalidControlsAndSegmentLeaveSourceAndHistoryUnchanged()
    {
        var doc = Doc(); string before = doc.Svg;
        Assert.Throws<InvalidDataException>(() => doc.SetAnimationSpline(0, 0, new(double.NaN, 0, 1, 1)));
        Assert.Throws<InvalidDataException>(() => doc.SetAnimationSpline(0, 0, new(0, 0, 1, 1.1)));
        Assert.Throws<InvalidDataException>(() => doc.SetAnimationSpline(0, 2, XyvDocument.Spline.Ease));
        Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
    }
}