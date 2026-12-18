using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0604
{
    private static XyvDocument Doc(string animations) => XyvDocument.ParsePreview(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='50' height='50' fill='#abcdef' opacity='1'>{animations}</rect></svg>");
    private const string Tracks = "<animate attributeName='opacity' values='0;0.4;0.7;1' dur='6s'/><animate attributeName='width' values='10;20;30;40' dur='6s'/>";

    [Fact]
    public void SplinePreviewMatchesCommittedCurveWithoutChangingDocument()
    {
        var doc = Doc(Tracks); doc.SetAnimationInterpolation(0, "spline");
        string before = doc.Svg; var playback = doc.CreatePlayback();
        var draft = playback.PreviewCurveSpline(0, 1, XyvDocument.Spline.EaseIn);
        Assert.Equal(before, doc.Svg);
        Assert.Equal(XyvDocument.Spline.Linear, doc.GetAnimationInterpolation(0).Splines[1]);
        Assert.True(doc.SetAnimationSpline(0, 1, XyvDocument.Spline.EaseIn));
        Assert.Equal(draft[0].Points.ToArray(), doc.CreatePlayback().GetCurves(0)[0].Points.ToArray());
        doc.Undo(); Assert.Equal(before, doc.Svg);
    }

    [Fact]
    public void EventBeginSupportsSplineEditing()
    {
        var doc = Doc("<animate id='start' attributeName='opacity' values='1;0.5' dur='2s'/><animate attributeName='width' values='10;20' begin='start.end' dur='2s'/>");
        Assert.Empty(doc.CreatePlayback().Diagnostics);
        Assert.True(doc.SetAnimationSpline(1, 0, XyvDocument.Spline.EaseOut));
        Assert.Equal(2d, doc.CreatePlayback().Channels[1].Begin);
        Assert.Equal(XyvDocument.Spline.EaseOut, doc.GetAnimationInterpolation(1).Splines[0]);
        Assert.Empty(doc.CreatePlayback().Diagnostics);
    }

    [Fact]
    public void BatchPreviewMatchesOneAtomicCommitAcrossChannels()
    {
        var doc = Doc(Tracks); var playback = doc.CreatePlayback(); string before = doc.Svg;
        var selection = new Dictionary<int, int[]> { [0] = [1, 2], [1] = [1] };
        var range = playback.GetCurveMoveRange(selection);
        Assert.InRange(range.First, -2, -1.99); Assert.InRange(range.Last, 1.99, 2);
        var preview = playback.PreviewCurveMove(selection, .5);
        Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
        Assert.True(doc.MoveAnimationKeys(selection, .5));
        foreach (int source in selection.Keys)
            Assert.Equal(preview[source][0].Points.ToArray(), doc.CreatePlayback().GetCurves(source)[0].Points.ToArray());
        doc.Undo(); Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
    }

    [Fact]
    public void BatchWithFixedEndpointCannotMoveAndRejectsPreviewOutsideRange()
    {
        var doc = Doc(Tracks); var playback = doc.CreatePlayback();
        var selection = new Dictionary<int, int[]> { [0] = [1], [1] = [0] };
        Assert.Equal((0d, 0d), playback.GetCurveMoveRange(selection));
        Assert.Throws<InvalidDataException>(() => playback.PreviewCurveMove(selection, .5));
        Assert.False(doc.CanUndo);
    }
}