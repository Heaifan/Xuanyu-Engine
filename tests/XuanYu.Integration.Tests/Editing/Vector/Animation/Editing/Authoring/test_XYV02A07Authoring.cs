using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A07Authoring
{
    private static XyvDocument Doc(string body = "") => XyvDocument.ParsePreview(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='20' height='20' fill='#ff0000'>{body}</rect><rect x='50' y='10' width='20' height='20' fill='#0000ff'/></svg>");
    [Fact]
    public void CreateFirstChannelAndEditItsKeys()
    {
        var doc = Doc(); string before = doc.Svg;
        int source = doc.AddAnimationChannel(0, "opacity", "1", "0", 1, 4);
        Assert.Equal(0, source); Assert.Contains("animate", doc.Svg);
        var p = doc.CreatePlayback(); Assert.Empty(p.Diagnostics);
        Assert.Equal("0.5", p.SampleChannel(source, 3));
        Assert.Equal(new[] { 1d, 5d }, p.Channels.Single().KeySeconds.ToArray());
        Assert.True(doc.InsertAnimationKey(source, 3));
        Assert.Equal(3, doc.CreatePlayback().Channels.Single().KeySeconds.Count);
        doc.Undo(); doc.Undo(); Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
        doc.Redo(); Assert.Single(doc.Animations);
    }
    [Fact]
    public void CreateTransformAndSelectCorrectSourceOrder()
    {
        var doc = Doc("<animate attributeName='opacity' values='1;0' dur='2s'/>");
        int source = doc.AddAnimationChannel(1, "translate", "0 0", "20 10", 0, 2);
        Assert.Equal(1, source); Assert.Equal("translate(10 5)", doc.CreatePlayback().SampleChannel(source, 1));
        Assert.Contains("animateTransform", doc.Svg);
        Assert.True(doc.DeleteAnimationChannel(0)); Assert.Single(doc.Animations); Assert.Equal(2, doc.Layers.Count);
        Assert.Equal("translate(10 5)", doc.CreatePlayback().SampleChannel(0, 1));
        doc.Undo(); Assert.Equal(2, doc.Animations.Count); doc.Redo(); Assert.Single(doc.Animations);
    }
    [Fact]
    public void InsertingEarlierChannelKeepsOriginalChannelNative()
    {
        var doc = Doc();
        doc.AddAnimationChannel(1, "opacity", "1", "0", 0, 2);
        int source = doc.AddAnimationChannel(0, "visibility", "visible", "hidden", 0, 2);
        Assert.Equal(0, source);
        var p = doc.CreatePlayback(); Assert.Empty(p.Diagnostics);
        Assert.Equal("visible", p.SampleChannel(0, 1));
        Assert.Equal("hidden", p.SampleChannel(0, 2));
        Assert.Equal("0.5", p.SampleChannel(1, 1));
    }
    [Fact]
    public void RejectInvalidChannelWithoutChangingHistory()
    {
        var doc = Doc(); string before = doc.Svg;
        Assert.Throws<InvalidDataException>(() => doc.AddAnimationChannel(0, "opacity", "bad", "0", 0, 2));
        Assert.Throws<InvalidDataException>(() => doc.AddAnimationChannel(0, "r", "1", "2", 0, 2));
        Assert.Throws<InvalidDataException>(() => doc.AddAnimationChannel(0, "opacity", "1", "0", 0, 0));
        Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
    }
    [Fact]
    public void RejectDeleteWithLiveEventDependency()
    {
        var doc = Doc("<animate id='a' attributeName='opacity' values='1;0' dur='2s'/><animate attributeName='x' values='10;20' begin='a.end' dur='2s'/>");
        string before = doc.Svg; Assert.Empty(doc.CreatePlayback().Diagnostics);
        Assert.Throws<InvalidDataException>(() => doc.DeleteAnimationChannel(0));
        Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
        Assert.True(doc.DeleteAnimationChannel(1)); Assert.True(doc.DeleteAnimationChannel(0));
        Assert.Empty(doc.Animations); Assert.True(doc.HasDrawable);
    }
    [Fact]
    public void BoxSelectionUsesActualLayerBoundsAndScope()
    {
        var doc = Doc(); var before = doc.Svg;
        Assert.Equal(new[] { 0 }, XyvBoxSelection.Pick(doc, null, new(0, 0), new(40, 40), []));
        Assert.Empty(XyvBoxSelection.Pick(doc, null, new(15, 15), new(25, 25), []));
        Assert.Equal(new[] { 0 }, XyvBoxSelection.Pick(doc, null, new(25, 25), new(15, 15), []));
        Assert.Equal(new[] { 1 }, XyvBoxSelection.Pick(doc, null, new(0, 0), new(100, 100), [1]));
        Assert.Equal(before, doc.Svg); Assert.False(doc.CanUndo);
    }
}