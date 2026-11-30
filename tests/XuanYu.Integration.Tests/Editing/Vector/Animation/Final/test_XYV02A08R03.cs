using System.Globalization;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A08R03
{
    [Fact]
    public void SnapsToActualTicksOrKeysWithinPixelThreshold()
    {
        var ticks = XyvTimeInput.Ticks(0, 2, 1000).ToArray();
        Assert.Contains(.4, ticks);
        Assert.Equal(.4, XyvTimeInput.Snap(.403, true, .002, ticks, [.67]), 9);
        Assert.Equal(.67, XyvTimeInput.Snap(.678, true, .002, ticks, [.67]), 9);
        Assert.Equal(.73, XyvTimeInput.Snap(.73, true, .002, ticks, [.67]), 9);
        Assert.Equal(.403, XyvTimeInput.Snap(.403, false, .002, ticks, [.67]), 9);
    }
    [Fact]
    public void StepClampsAndDoesNotSnap()
    {
        Assert.Equal(1.1, XyvTimeInput.Step(1, 1, false, 2), 9);
        Assert.Equal(1.01, XyvTimeInput.Step(1, 1, true, 2), 9);
        Assert.Equal(.99, XyvTimeInput.Step(1, -1, true, 2), 9);
        Assert.Equal(0d, XyvTimeInput.Step(.005, -1, true, 2));
        Assert.Equal(2d, XyvTimeInput.Step(1.995, 1, true, 2));
    }
    [Fact]
    public void SplineInsertPreservesRealSamplesAndNativeSegments()
    {
        var d = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='50' height='50' fill='#abcdef'><animate attributeName='opacity' values='1;0' dur='2s' calcMode='spline' keySplines='0.42 0 0.58 1'/></rect></svg>");
        var before = d.CreatePlayback(); string original = d.Svg;
        Assert.True(d.InsertAnimationKey(0, .7));
        var after = d.CreatePlayback(); Assert.Empty(after.Diagnostics);
        Assert.Equal(2, d.GetAnimationInterpolation(0).Splines.Count);
        Assert.Equal(3, after.Channels.Single().KeySeconds.Count);
        double Value(XyvPlayback p, double t) => double.Parse(p.SampleChannel(0, t)!, CultureInfo.InvariantCulture);
        for (int i = 0; i < 20; i++) Assert.InRange(Math.Abs(Value(before, i / 10d) - Value(after, i / 10d)), 0, 1e-6);
        d.Undo(); Assert.Equal(original, d.Svg); Assert.False(d.CanUndo);
        d.Redo(); Assert.Equal(3, d.CreatePlayback().Channels.Single().KeySeconds.Count);
    }
    [Fact]
    public void CanvasSizeIsUndoableAndExportsNativeBounds()
    {
        var d = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' width='50' height='50' fill='#abcdef'/></svg>");
        string original = d.Svg;
        Assert.True(d.SetCanvasSize(-20, -10, 200, 150));
        Assert.Equal(200f, d.ViewBox.Width); Assert.Equal(-20f, d.ViewBox.X);
        using var stream = new MemoryStream(); d.Export(stream); stream.Position = 0;
        var root = XElement.Load(stream);
        Assert.Equal("-20 -10 200 150", (string?)root.Attribute("viewBox"));
        Assert.Equal("200", (string?)root.Attribute("width"));
        Assert.Throws<InvalidDataException>(() => d.SetCanvasSize(0, 0, 0, 100));
        d.Undo(); Assert.Equal(original, d.Svg);
    }
}