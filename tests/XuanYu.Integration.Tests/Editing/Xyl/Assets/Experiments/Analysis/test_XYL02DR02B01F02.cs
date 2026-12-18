using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR02B01F02
{
    [Fact]
    public void ZoomPreservesCursorAnchorAndMinimumSpan()
    {
        var range = XylExperimentPlotRange.Full.Zoom(0.25, 0.5, 0.01);
        Assert.Equal(0.125, range.Start, 10);
        Assert.Equal(0.625, range.End, 10);
        Assert.Equal(0.25, range.At(0.25), 10);
        range = range.Zoom(0.5, 0.0001, 0.01);
        Assert.Equal(0.01, range.Span, 10);
        Assert.Equal(0.5, range.Fraction(range.At(0.5)), 10);
    }

    [Fact]
    public void PanStopsAtDataBoundariesAndKeepsSpan()
    {
        var range = XylExperimentPlotRange.Full.Zoom(0.5, 0.5, 0.01);
        var left = range.Pan(-10);
        var right = range.Pan(10);
        Assert.Equal(0, left.Start, 10);
        Assert.Equal(0.5, left.End, 10);
        Assert.Equal(0.5, right.Start, 10);
        Assert.Equal(1, right.End, 10);
        Assert.Equal(XylExperimentPlotRange.Full, right.Zoom(0.5, 100, 0.01));
    }

    [Fact]
    public void BoxSelectionUsesCurrentWindowAndAllowsReverseDrag()
    {
        var range = XylExperimentPlotRange.Full.Zoom(0.5, 0.5, 0.01);
        var selected = range.Select(0.8, 0.2, 0.01);
        Assert.Equal(0.35, selected.Start, 10);
        Assert.Equal(0.65, selected.End, 10);
        var narrow = range.Select(0.5, 0.5, 0.1);
        Assert.Equal(0.45, narrow.Start, 10);
        Assert.Equal(0.55, narrow.End, 10);
    }
}