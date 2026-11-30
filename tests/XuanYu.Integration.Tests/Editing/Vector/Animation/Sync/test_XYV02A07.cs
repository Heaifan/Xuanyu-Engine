using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A07
{
    private const string Head = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='50' height='50' fill='#abcdef'>";
    private const string Tail = "</rect></svg>";
    private const string Animation = "<animate id='a' attributeName='opacity' values='0;0.5;1' dur='4s' fill='freeze'/>";

    [Fact]
    public void ExactSourceOrderHandlesSameLineAndMultilineTags()
    {
        string svg = Head + "<!-- <animate/> -->\r\n" + Animation +
            "<animateTransform id='b'\r\n attributeName='transform' type='translate' values='0 0;20 5' dur='4s'/>" + Tail;
        var index = new XyvSourceAnimationIndex(svg);
        var doc = XyvDocument.ParsePreview(svg);
        Assert.Equal(doc.Animations.Count, index.Spans.Count);
        Assert.Equal(0, index.AtOffset(svg.IndexOf("id='a'", StringComparison.Ordinal)));
        Assert.Equal(1, index.AtOffset(svg.IndexOf("type='translate'", StringComparison.Ordinal)));
        Assert.Equal(-1, index.AtOffset(svg.IndexOf("<!--", StringComparison.Ordinal)));
        Assert.Equal(-1, index.AtLine(2)); Assert.Equal(1, index.AtLine(3));
        Assert.Equal(Animation, svg[index.Spans[0].Start..index.Spans[0].End]);
    }

    [Fact]
    public void NamespaceAndQuotedGreaterThanDoNotEndTagEarly()
    {
        string svg = "<s:svg xmlns:s='http://www.w3.org/2000/svg'><s:rect><s:animate id='a>b'\n attributeName='x'/></s:rect></s:svg>";
        var index = new XyvSourceAnimationIndex(svg); var span = Assert.Single(index.Spans);
        Assert.StartsWith("<s:animate", svg[span.Start..span.End]);
        Assert.EndsWith("attributeName='x'/>", svg[span.Start..span.End]);
        Assert.Equal(0, index.AtOffset(svg.IndexOf("attributeName", StringComparison.Ordinal)));
        Assert.Equal(-1, index.AtOffset(span.End));
    }

    [Fact]
    public void SourceCurveTimelineAndUndoUseSameDocument()
    {
        var doc = XyvDocument.ParsePreview(Head + Animation + Tail);
        string initial = doc.Svg;
        var old = doc.CreatePlayback();
        string raw = initial.Replace("0;0.5;1", "0;0.8;1").Replace("4s", "8s");
        Assert.True(doc.ApplyPreview(doc.CreateSourcePreview(raw)));
        string edited = doc.Svg; var playback = doc.CreatePlayback();
        Assert.Equal(4d, playback.Channels[0].KeySeconds[1]);
        Assert.Equal(.8, playback.GetCurves(0)[0].Keys[1].Value, 9);
        Assert.Equal(2d, old.Channels[0].KeySeconds[1]);
        Assert.True(doc.EditAnimationCurveKey(0, 0, 1, 3, .6));
        playback = doc.CreatePlayback();
        Assert.Equal(3d, playback.Channels[0].KeySeconds[1], 9);
        Assert.Equal(.6, playback.GetCurves(0)[0].Keys[1].Value, 9);
        Assert.Contains("keyTimes", doc.Svg);
        Assert.True(doc.SetAnimationKeyValue(0, 1, "0.4"));
        Assert.Equal(.4, doc.CreatePlayback().GetCurves(0)[0].Keys[1].Value, 9);
        doc.Undo(); doc.Undo(); Assert.Equal(edited, doc.Svg);
        doc.Undo(); Assert.Equal(initial, doc.Svg);
        doc.Redo(); Assert.Equal(edited, doc.Svg);
    }

    [Fact]
    public void InvalidDraftDoesNotChangeLastCommittedAnimation()
    {
        var doc = XyvDocument.ParsePreview(Head + Animation + Tail); string initial = doc.Svg;
        Assert.ThrowsAny<Exception>(() => doc.CreateSourcePreview("<svg"));
        Assert.Equal(initial, doc.Svg); Assert.False(doc.CanUndo);
        Assert.Empty(doc.CreatePlayback().Diagnostics);
        Assert.False(doc.ApplyPreview(doc.CreateSourcePreview(initial)));
        Assert.False(doc.CanUndo);
    }

    [Fact]
    public void SourceIndexesIncludeUnsupportedDeclarations()
    {
        var doc = XyvDocument.ParsePreview(Head + "<animate attributeName='unknown' values='0;1' dur='4s'/>" + Animation + Tail);
        var index = new XyvSourceAnimationIndex(doc.FormattedSource);
        Assert.Equal(2, index.Spans.Count);
        var playback = doc.CreatePlayback(); Assert.Single(playback.Diagnostics);
        Assert.Equal(1, Assert.Single(playback.Channels).SourceIndex);
        Assert.Equal(1, index.AtOffset(index.Spans[1].Start));
    }
}