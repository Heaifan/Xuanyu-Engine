using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0502A
{
    private static XyvDocument Doc(string animation) => XyvDocument.ParsePreview($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect id='body' width='50' height='50' opacity='1'>{animation}</rect></svg>");
    private static XyvDocument Linear() => Doc("<animate attributeName='opacity' values='0;0.5;1' dur='4s'/>");
    [Fact]
    public void MoveAndHistoryUpdateRealPlayback()
    {
        var d = Linear(); Assert.True(d.MoveAnimationKeys(0, [1], 1));
        Assert.Equal(new double[] { 0, 3, 4 }, d.CreatePlayback().Channels.Single().KeySeconds.ToArray());
        d.Undo(); Assert.Equal(2d, d.CreatePlayback().Channels.Single().KeySeconds[1]);
        d.Redo(); Assert.Equal(3d, d.CreatePlayback().Channels.Single().KeySeconds[1]);
    }
    [Fact]
    public void InsertSamplesAndDeleteRestoresKeyCount()
    {
        var d = Linear(); Assert.True(d.InsertAnimationKey(0, 1));
        var c = d.CreatePlayback().Channels.Single(); Assert.Equal("0.25", c.KeyValues[1]);
        Assert.Equal(new double[] { 0, 1, 2, 4 }, c.KeySeconds.ToArray());
        Assert.True(d.DeleteAnimationKeys(0, [1])); Assert.Equal(3, d.CreatePlayback().Channels.Single().KeySeconds.Count);
    }
    [Fact]
    public void PasteAndValueEditAreSingleTransactions()
    {
        var d = Linear(); Assert.True(d.PasteAnimationKeys(0, [1, 3], ["0.2", "0.7"]));
        Assert.Equal(5, d.CreatePlayback().Channels.Single().KeyValues.Count);
        Assert.True(d.SetAnimationKeyValue(0, 1, "0.4"));
        Assert.Equal(0.4, double.Parse(d.CreatePlayback().Channels.Single().KeyValues[1], System.Globalization.CultureInfo.InvariantCulture));
        d.Undo(); Assert.Equal(5, d.CreatePlayback().Channels.Single().KeyValues.Count);
        d.Undo(); Assert.Equal(3, d.CreatePlayback().Channels.Single().KeyValues.Count);
    }
    [Fact]
    public void InvalidMoveAndInvalidValueLeaveDocumentUnchanged()
    {
        var d = Linear(); string before = d.Svg;
        Assert.Throws<InvalidDataException>(() => d.MoveAnimationKeys(0, [1], 2));
        Assert.Throws<InvalidDataException>(() => d.SetAnimationKeyValue(0, 1, "not-a-number"));
        Assert.Equal(before, d.Svg); Assert.False(d.CanUndo);
    }
    [Fact]
    public void SplineMoveKeepsCurvesAndInsertSplitsSegment()
    {
        var d = Doc("<animate attributeName='opacity' values='0;0.5;1' dur='4s' calcMode='spline' keySplines='0.3 0 0.7 1;0.3 0 0.7 1'/>");
        Assert.True(d.MoveAnimationKeys(0, [1], 1)); string before = d.Svg;
        Assert.Contains("keySplines=\"0.3 0 0.7 1;0.3 0 0.7 1\"", before);
        Assert.True(d.InsertAnimationKey(0, 1));
        Assert.Equal(3, d.GetAnimationInterpolation(0).Splines.Count);
        Assert.Equal(4, d.CreatePlayback().Channels.Single().KeySeconds.Count);
        d.Undo(); Assert.Equal(before, d.Svg);
    }
    [Fact]
    public void MultiMoveAndTransformValuesRemainNative()
    {
        var d = Doc("<animateTransform attributeName='transform' type='translate' values='0 0;10 0;20 0;30 0' dur='6s'/>");
        Assert.True(d.MoveAnimationKeys(0, [1, 2], 0.5));
        Assert.Equal(new double[] { 0, 2.5, 4.5, 6 }, d.CreatePlayback().Channels.Single().KeySeconds.ToArray());
        Assert.True(d.SetAnimationKeyValue(0, 1, "translate(12 2)"));
        Assert.Contains("12 2", d.Svg);
        Assert.Equal("translate(12 2)", d.CreatePlayback().Channels.Single().KeyValues[1]);
    }
    [Fact]
    public void BatchMoveAcrossChannelsIsOneHistoryEntry()
    {
        var d = Doc("<animate attributeName='opacity' values='0;0.5;1' dur='4s'/><animate attributeName='width' values='10;20;30' dur='4s'/>");
        var keys = new Dictionary<int, int[]> { [0] = [1], [1] = [1] };
        Assert.True(d.MoveAnimationKeys(keys, 0.5));
        Assert.All(d.CreatePlayback().Channels, c => Assert.Equal(2.5, c.KeySeconds[1]));
        d.Undo(); Assert.All(d.CreatePlayback().Channels, c => Assert.Equal(2d, c.KeySeconds[1]));
        Assert.False(d.CanUndo);
        d.Redo(); Assert.All(d.CreatePlayback().Channels, c => Assert.Equal(2.5, c.KeySeconds[1]));
    }
    [Fact]
    public void BatchMoveFailureLeavesEveryChannelUnchanged()
    {
        var d = Doc("<animate attributeName='opacity' values='0;0.5;1' dur='4s'/><animate attributeName='width' values='10;20;30' dur='4s'/>");
        string before = d.Svg;
        Assert.Throws<InvalidDataException>(() => d.MoveAnimationKeys(new Dictionary<int, int[]> { [0] = [1], [1] = [0] }, 0.5));
        Assert.Equal(before, d.Svg); Assert.False(d.CanUndo);
    }
    [Fact]
    public void BatchValuesAndDeleteShareHistory()
    {
        var d = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect width='20' height='20'><animate attributeName='opacity' values='0;0.5;1' dur='4s'/></rect><rect x='30' width='20' height='20'><animate attributeName='opacity' values='0;0.6;1' dur='4s'/></rect></svg>");
        var keys = new Dictionary<int, int[]> { [0] = [1], [1] = [1] };
        Assert.True(d.SetAnimationKeyValues(keys, "0.25"));
        Assert.All(d.CreatePlayback().Channels, c => Assert.Equal("0.25", c.KeyValues[1]));
        Assert.True(d.DeleteAnimationKeys(keys));
        Assert.All(d.CreatePlayback().Channels, c => Assert.Equal(2, c.KeySeconds.Count));
        d.Undo(); Assert.All(d.CreatePlayback().Channels, c => Assert.Equal("0.25", c.KeyValues[1]));
    }
}