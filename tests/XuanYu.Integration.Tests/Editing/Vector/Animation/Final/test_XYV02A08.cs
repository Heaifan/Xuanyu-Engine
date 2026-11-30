using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A08
{
    [Fact]
    public void AuthorEditExportReopenAndEvaluate()
    {
        var doc = new XyvDocument();
        doc.AddRectangle(10, 10, 20, 20);
        int source = doc.AddAnimationChannel(0, "opacity", "1", "0", 0, 4);
        Assert.True(doc.InsertAnimationKey(source, 2));
        Assert.True(doc.EditAnimationCurveKey(source, 0, 1, 1, .8));
        Assert.True(doc.SetAnimationSpline(source, 0, XyvDocument.Spline.EaseIn));
        var before = doc.CreatePlayback();
        Assert.Empty(before.Diagnostics);
        Assert.Equal(new[] { 0d, 1d, 4d }, before.Channels.Single().KeySeconds.ToArray());
        using var stream = new MemoryStream();
        doc.Export(stream); stream.Position = 0;
        var reopened = new XyvDocument(); reopened.Open(stream);
        Assert.False(reopened.CanUndo);
        var after = reopened.CreatePlayback(); Assert.Empty(after.Diagnostics);
        Assert.Equal(doc.Svg, reopened.Svg);
        Assert.Equal("spline", after.Channels.Single().Interpolation);
        Assert.Equal(before.GetCurves(source).Single().Points.ToArray(), after.GetCurves(source).Single().Points.ToArray());
        foreach (double time in new[] { 0d, .5, 1, 2, 4 })
            Assert.Equal(before.SampleChannel(source, time), after.SampleChannel(source, time));
        Assert.True(reopened.DeleteAnimationChannel(source)); Assert.Empty(reopened.Animations);
        reopened.Undo(); Assert.Single(reopened.Animations);
        reopened.Redo(); Assert.Empty(reopened.Animations); Assert.True(reopened.HasDrawable);
    }

    [Fact]
    public void LocalizedSearchDoesNotAlterNativeDocument()
    {
        var doc = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><ellipse cx='20' cy='20' rx='10' ry='5' fill='#ff0000'><animate attributeName='cx' values='20;30' dur='2s'/><animate attributeName='ry' values='5;8' dur='2s'/></ellipse></svg>");
        string source = doc.Svg; var playback = doc.CreatePlayback();
        Assert.Empty(playback.Diagnostics);
        var tree = new XyvTimelineTree(doc, playback);
        foreach (var (query, expected) in new[] { ("cx", 0), ("中心 X", 0), ("垂直半径", 1), ("ry：垂直半径", 1) })
        {
            var rows = tree.VisibleRows(new HashSet<string>(), query);
            Assert.Equal(expected, Assert.Single(rows, r => !r.IsGroup).ChannelIndex);
        }
        Assert.Equal(source, doc.Svg); Assert.False(doc.CanUndo);
    }

    [Fact]
    public void PropertyNamesPreserveRawKeysAndUnknownNames()
    {
        Assert.Equal("cx：中心 X", XyvAnimationPropertyLabel.Format("cx"));
        Assert.Equal("cy：中心 Y", XyvAnimationPropertyLabel.Format("cy"));
        Assert.Equal("rx：水平半径", XyvAnimationPropertyLabel.Format("rx"));
        Assert.Equal("ry：垂直半径", XyvAnimationPropertyLabel.Format("ry"));
        Assert.Equal("x1：起点 X", XyvAnimationPropertyLabel.Format("x1"));
        Assert.Equal("y2：终点 Y", XyvAnimationPropertyLabel.Format("y2"));
        Assert.Equal("unknown", XyvAnimationPropertyLabel.Format("unknown"));
    }
}