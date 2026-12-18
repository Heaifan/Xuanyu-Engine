using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVL01ABCR01
{
    private static XyvDocument Doc() => XyvDocument.ParsePreview("""
        <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>
          <rect data-xyv-id='11111111111111111111111111111111' width='20' height='20'>
            <animate attributeName='opacity' values='0;1' dur='4s'/>
            <animate attributeName='width' values='10;20' dur='4s'/>
          </rect>
          <rect data-xyv-id='22222222222222222222222222222222' x='30' width='20' height='20'>
            <animate attributeName='opacity' values='1;0' dur='4s'/>
          </rect>
          <rect data-xyv-id='33333333333333333333333333333333' x='60' width='20' height='20'/>
        </svg>
        """);
    [Fact]
    public void LayerSelectionMapsAllItsChannelsWithoutKeys()
    {
        var doc = Doc(); var p = doc.CreatePlayback(); var ids = doc.Tree.Select(x => x.Id).ToArray();
        Assert.Equal(new[] { 0, 1 }, XyvLayerChannelSelection.Sources(doc, p, [ids[0]]));
        Assert.Equal(new[] { 0, 1, 2 }, XyvLayerChannelSelection.Sources(doc, p, [ids[0], ids[1]]));
        Assert.Empty(XyvLayerChannelSelection.Sources(doc, p, [ids[2]]));
    }
    [Fact]
    public void ChannelSelectionReturnsDistinctTargets()
    {
        var doc = Doc(); var ids = doc.Tree.Select(x => x.Id).ToArray();
        Assert.Equal(new[] { ids[1], ids[0] }, XyvLayerChannelSelection.Layers(doc, [2, 1, 0]));
        Assert.Empty(XyvLayerChannelSelection.Layers(doc, []));
    }
    [Fact]
    public void ExplicitVisibilityKeepsIsolationAndRestoresPriorHiddenChannels()
    {
        var state = new XyvChannelVisibility(); state.SetVisible(["b"], false);
        state.ToggleSolo(["a", "c"]); state.SetVisible(["a"], false); state.SetVisible(["a"], true);
        Assert.True(state.IsVisible("a")); Assert.False(state.IsListed("b"));
        state.ToggleSolo([]); Assert.False(state.IsVisible("b")); Assert.True(state.IsVisible("c"));
    }
}