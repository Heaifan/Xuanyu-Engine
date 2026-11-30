using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVL01ABC
{
    [Fact]
    public void SoloRestoresPriorVisibility()
    {
        var state = new XyvChannelVisibility(); state.Toggle(["b"]);
        state.ToggleSolo(["a", "c"]);
        Assert.True(state.IsVisible("a")); Assert.True(state.IsVisible("c")); Assert.False(state.IsListed("b"));
        state.ToggleSolo([]); Assert.False(state.IsVisible("b")); Assert.True(state.IsVisible("c"));
    }
    [Fact]
    public void RebindUsesIdentityNotDeclarationOrder()
    {
        var state = new XyvChannelVisibility(); state.Toggle(["b"]);
        state.Rebind(["b", "a"], false); Assert.False(state.IsVisible("b")); Assert.True(state.IsVisible("a"));
        state.Rebind(["b", "a"], true); Assert.True(state.IsVisible("b"));
    }
    [Fact]
    public void GroupEyesToggleAllAndPreserveOtherChannels()
    {
        var state = new XyvChannelVisibility(); state.Toggle(["a"]); state.Toggle(["a", "b"]);
        Assert.False(state.IsVisible("a")); Assert.False(state.IsVisible("b")); Assert.True(state.IsVisible("c"));
        state.Toggle(["a", "b"]); Assert.True(state.IsVisible("a")); Assert.True(state.IsVisible("b"));
    }
}