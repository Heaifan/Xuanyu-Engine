using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVL01DE
{
    private static XyvDocument Doc() => XyvDocument.ParsePreview("""
        <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>
          <rect id='gear' data-xyv-id='11111111111111111111111111111111' width='20' height='20'>
            <animate id='alpha' attributeName='opacity' values='0;1' dur='4s'/>
            <animate attributeName='width' values='10;20' dur='4s'/>
          </rect>
          <rect id='body' data-xyv-id='22222222222222222222222222222222' x='30' width='20' height='20'>
            <animate attributeName='opacity' values='1;0' dur='4s'/>
          </rect>
        </svg>
        """);
    [Theory]
    [InlineData("02", 1)]
    [InlineData("gear width", 1)]
    [InlineData("alpha", 0)]
    [InlineData("body 不透明度", 2)]
    public void SearchKeepsParentAndMatchesOriginalChannel(string query, int source)
    {
        var doc = Doc(); var playback = doc.CreatePlayback(); var tree = new XyvTimelineTree(doc, playback);
        var rows = tree.VisibleRows(new HashSet<string>(), query);
        Assert.Contains(rows, r => r.IsGroup);
        var channel = Assert.Single(rows, r => !r.IsGroup);
        Assert.Equal(source, playback.Channels[channel.ChannelIndex].SourceIndex);
        Assert.All(rows, r => Assert.Equal(new[] { channel.ChannelIndex }, r.Channels));
    }
    [Fact]
    public void TreeCacheTracksCommitUndoAndRedo()
    {
        var doc = Doc(); var original = doc.Tree; Assert.Same(original, doc.Tree);
        doc.RenameLayer(0, "changed"); var edited = doc.Tree;
        Assert.NotSame(original, edited); Assert.Equal("changed", edited[0].Label);
        doc.Undo(); Assert.Equal(original[0], doc.Tree[0]);
        doc.Redo(); Assert.Equal(edited[0], doc.Tree[0]);
    }
    [Fact]
    public void RestoreAllClearsSoloAndHidden()
    {
        var state = new XyvChannelVisibility(); state.SetVisible(["b"], false); state.ToggleSolo(["a"]);
        state.RestoreAll(); Assert.False(state.IsSolo); Assert.True(state.IsVisible("b"));
    }
    [Fact]
    public void AnonymousGeometryAndGradientResourcesHaveDifferentGroups()
    {
        var doc = XyvDocument.ParsePreview("""
            <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>
              <defs><linearGradient id='shade'>
                <stop offset='0' stop-color='#ff0000'>
                  <animate attributeName='stop-color' values='#ff0000;#0000ff' dur='4s'/>
                </stop><stop offset='1' stop-color='#ffffff'/>
              </linearGradient></defs>
              <rect width='20' height='20' fill='url(#shade)'>
                <animate attributeName='opacity' values='0;1' dur='4s'/>
              </rect>
            </svg>
            """);
        var playback = doc.CreatePlayback(); Assert.Empty(playback.Diagnostics);
        var tree = new XyvTimelineTree(doc, playback);
        var rows = tree.VisibleRows(new HashSet<string>());
        var category = Assert.Single(rows, r => r.Id.StartsWith("resource:", StringComparison.Ordinal));
        Assert.Equal("渐变资源", category.Label);
        Assert.Equal(new[] { 0 }, category.Channels.ToArray());
        var geometry = Assert.Single(rows, r => r.IsGroup && r.Depth == 0 && r.Id.StartsWith("path:", StringComparison.Ordinal));
        Assert.Equal(new[] { 1 }, geometry.Channels.ToArray());
        var resource = Assert.Single(rows, r => r.IsGroup && r.Depth == 1);
        Assert.Equal(new[] { 0 }, resource.Channels.ToArray());
        var collapsed = tree.VisibleRows(new HashSet<string> { category.Id });
        var channel = Assert.Single(collapsed, r => !r.IsGroup);
        Assert.Equal(1, playback.Channels[channel.ChannelIndex].SourceIndex);
        var found = tree.VisibleRows(new HashSet<string>(), "渐变资源");
        Assert.Contains(found, r => r.Id == category.Id);
        Assert.All(found, r => Assert.Equal(new[] { 0 }, r.Channels.ToArray()));
    }
}