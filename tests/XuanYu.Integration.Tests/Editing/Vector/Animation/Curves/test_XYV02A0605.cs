using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0605
{
    private static XyvDocument Doc() => XyvDocument.ParsePreview(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='50' height='50' fill='#abcdef'>" +
        "<animate attributeName='opacity' values='0;0.4;0.7;1' dur='6s'/>" +
        "<animate attributeName='width' values='10;20;30;40' dur='6s'/></rect></svg>");

    [Fact]
    public void MixedCurveEditsUndoRedoInExactOrder()
    {
        var doc = Doc(); var states = new List<string> { doc.Svg };
        void Save(bool changed) { Assert.True(changed); states.Add(doc.Svg); }
        Save(doc.EditAnimationCurveKey(0, 0, 1, 2.5, .5));
        Save(doc.SetAnimationInterpolation(0, "spline"));
        Save(doc.SetAnimationSpline(0, 1, XyvDocument.Spline.EaseInOut));
        Save(doc.MoveAnimationKeys(new Dictionary<int, int[]> { [0] = [1], [1] = [2] }, .25));
        for (int i = states.Count - 2; i >= 0; i--)
        { Assert.True(doc.CanUndo); doc.Undo(); Assert.Equal(states[i], doc.Svg); Assert.Empty(doc.CreatePlayback().Diagnostics); }
        Assert.False(doc.CanUndo);
        for (int i = 1; i < states.Count; i++)
        { Assert.True(doc.CanRedo); doc.Redo(); Assert.Equal(states[i], doc.Svg); Assert.Empty(doc.CreatePlayback().Diagnostics); }
        Assert.False(doc.CanRedo);
        Assert.Equal(2.75, doc.CreatePlayback().Channels[0].KeySeconds[1], 9);
        Assert.Equal(XyvDocument.Spline.EaseInOut, doc.GetAnimationInterpolation(0).Splines[1]);
    }

    [Fact]
    public void SplineAndKeyPreviewsDoNotConsumeRedo()
    {
        var doc = Doc(); Assert.True(doc.SetAnimationSpline(0, 0, XyvDocument.Spline.Ease));
        Assert.True(doc.SetAnimationSpline(0, 0, XyvDocument.Spline.EaseOut));
        string after = doc.Svg; doc.Undo(); string before = doc.Svg;
        var playback = doc.CreatePlayback(); var limits = playback.GetCurveKeyLimits(0, 0, 1);
        playback.PreviewCurveKey(0, 0, 1, limits, limits.Constrain(2.2, .6));
        playback.PreviewCurveSpline(0, 0, XyvDocument.Spline.EaseIn);
        playback.PreviewCurveMove(new Dictionary<int, int[]> { [0] = [1], [1] = [1] }, .25);
        Assert.Equal(before, doc.Svg); Assert.True(doc.CanRedo);
        Assert.False(doc.SetAnimationSpline(0, 0, XyvDocument.Spline.Ease));
        Assert.True(doc.CanRedo); doc.Redo(); Assert.Equal(after, doc.Svg);
    }

    [Fact]
    public void SourceAndCurveChangesShareOneHistoryAndNewEditClearsRedo()
    {
        var doc = Doc(); string first = doc.Svg;
        Assert.True(doc.ApplySource(first.Replace("dur=\"6s\"", "dur=\"8s\"")));
        string edited = doc.Svg;
        Assert.True(doc.SetAnimationSpline(0, 0, XyvDocument.Spline.EaseIn));
        doc.Undo(); Assert.Equal(edited, doc.Svg);
        doc.Undo(); Assert.Equal(first, doc.Svg);
        doc.Redo(); Assert.Equal(edited, doc.Svg);
        Assert.True(doc.CanRedo);
        Assert.True(doc.SetAnimationInterpolation(0, "discrete"));
        Assert.False(doc.CanRedo); doc.Undo(); Assert.Equal(edited, doc.Svg);
    }
}