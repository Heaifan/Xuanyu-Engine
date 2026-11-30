using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0502B
{
    private static XyvDocument Doc() => XyvDocument.ParsePreview("""
        <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>
          <rect id='body' data-xyv-id='11111111111111111111111111111111' width='20' height='20'>
            <animate attributeName='opacity' values='0;0.5;1' dur='4s'/>
            <animate attributeName='width' values='10;20;30' dur='4s'/>
          </rect>
          <rect id='turret' data-xyv-id='22222222222222222222222222222222' x='30' width='20' height='20'>
            <animate attributeName='opacity' values='1;0.5;0' dur='4s'/>
          </rect>
        </svg>
        """);
    [Fact]
    public void LayerGroupingAndCollapseKeepOriginalChannelIndices()
    {
        var d = Doc(); var p = d.CreatePlayback(); var tree = new XyvTimelineTree(d, p);
        var rows = tree.VisibleRows(new HashSet<string>());
        Assert.Equal(5, rows.Count);
        Assert.Equal(new[] { 0, 1 }, rows[0].Channels.ToArray());
        Assert.Equal(0, rows[0].LayerIndex);
        Assert.Equal(new[] { 0, 1, 2 }, rows.Where(r => !r.IsGroup).Select(r => r.ChannelIndex).ToArray());
        var collapsed = tree.VisibleRows(new HashSet<string> { rows[0].Id });
        Assert.Equal(3, collapsed.Count);
        var visible = Assert.Single(collapsed, r => !r.IsGroup);
        Assert.Equal(2, p.Channels[visible.ChannelIndex].SourceIndex);
        Assert.True(d.MoveAnimationKeys(p.Channels[visible.ChannelIndex].SourceIndex, [1], .5));
        Assert.Equal(new[] { 2d, 2d, 2.5 }, d.CreatePlayback().Channels.Select(c => c.KeySeconds[1]).ToArray());
        d.Undo(); Assert.All(d.CreatePlayback().Channels, c => Assert.Equal(2d, c.KeySeconds[1]));
    }
    [Fact]
    public void AnonymousTargetsAreNotMergedByAttribute()
    {
        var d = XyvDocument.ParsePreview("""
            <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>
              <rect width='10' height='10'><animate attributeName='opacity' values='0;1' dur='4s'/></rect>
              <rect x='30' width='10' height='10'><animate attributeName='opacity' values='1;0' dur='4s'/></rect>
            </svg>
            """);
        var rows = new XyvTimelineTree(d, d.CreatePlayback()).VisibleRows(new HashSet<string>());
        var groups = rows.Where(r => r.IsGroup).ToArray();
        Assert.Equal(2, groups.Length); Assert.NotEqual(groups[0].Id, groups[1].Id);
        Assert.All(groups, g => Assert.Single(g.Channels));
    }
    [Fact]
    public void SamplingUsesDeclarationIndexRatherThanPlaybackOrder()
    {
        var d = XyvDocument.ParsePreview("""
            <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>
              <rect width='20' height='20'>
                <animate attributeName='opacity' values='0;1' begin='2s' dur='4s'/>
                <animate attributeName='visibility' values='hidden;visible' dur='4s'/>
                <animate attributeName='width' values='10;20;30' dur='4s'/>
              </rect>
            </svg>
            """);
        var p = d.CreatePlayback();
        Assert.Single(p.Diagnostics);
        Assert.Equal(new[] { 0, 2 }, p.Channels.Select(c => c.SourceIndex).ToArray());
        Assert.Null(p.SampleChannel(0, 1));
        Assert.Equal("0.25", p.SampleChannel(0, 3));
        Assert.Equal("15", p.SampleChannel(2, 1));
        Assert.True(d.InsertAnimationKey(2, 1));
        Assert.Equal("15", d.CreatePlayback().Channels[1].KeyValues[1]);
        d.Undo(); Assert.Equal(3, d.CreatePlayback().Channels[1].KeySeconds.Count);
    }
}