using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B03R03IpoRouting
{
    private static XylLinkArea[] Areas() => [new(48, 64, 188, 144), new(284, 64, 479, 171),
        new(284, 227, 479, 334), new(575, 64, 755, 189), new(851, 64, 991, 144)];

    [Fact]
    public void IpoChainUsesChannelsWithoutCrossingCardInteriors()
    {
        var areas = Areas();
        XylLinkEndpoints[] links = [new(new(183, 103), new(289, 136)), new(new(474, 107), new(289, 299)),
            new(new(474, 107), new(580, 136)), new(new(474, 270), new(580, 154)), new(new(750, 107), new(856, 103))];
        var routes = XylMathLinkRouting.Arrange(links, areas);
        for (int i = 0; i < links.Length; i++) AssertRoute(links[i], routes[i], areas);
        Assert.Contains(routes[1], p => p.Y > areas[1].Bottom && p.Y < areas[2].Top);
        var repeat = XylMathLinkRouting.Arrange(links, areas);
        for (int i = 0; i < links.Length; i++) Assert.Equal(routes[i], repeat[i]);
    }

    [Fact]
    public void BackwardAndSameColumnUpwardConnectionsAvoidNodes()
    {
        var areas = Areas();
        XylLinkEndpoints[] links = [new(new(750, 107), new(289, 299)), new(new(474, 270), new(289, 136))];
        var routes = XylMathLinkRouting.Arrange(links, areas);
        for (int i = 0; i < links.Length; i++) AssertRoute(links[i], routes[i], areas);
    }

    [Fact]
    public void SkippedColumnRoutesOutsideInterveningNode()
    {
        var areas = Areas(); var link = new XylLinkEndpoints(new(183, 103), new(580, 136));
        AssertRoute(link, Assert.Single(XylMathLinkRouting.Arrange([link], areas)), areas);
    }

    [Fact]
    public void OverlappingCardsMayUseExistingCurveAndEmptyGraphIsValid()
    {
        Assert.Empty(XylMathLinkRouting.Arrange([], []));
        var link = new XylLinkEndpoints(new(95, 40), new(55, 40));
        XylLinkArea[] areas = [new(0, 0, 100, 80), new(50, 0, 150, 80)];
        Assert.Empty(Assert.Single(XylMathLinkRouting.Arrange([link], areas)));
    }

    private static void AssertRoute(XylLinkEndpoints link, XylLinkPoint[] route, XylLinkArea[] areas)
    {
        Assert.True(route.Length >= 4); Assert.Equal(link.From, route[0]); Assert.Equal(link.To, route[^1]);
        for (int i = 1; i < route.Length; i++)
        {
            var a = route[i - 1]; var b = route[i];
            Assert.True(a.X == b.X || a.Y == b.Y);
            foreach (var r in areas)
            {
                if (i == 1 && link.From.X == r.Right - 5 && link.From.Y >= r.Top && link.From.Y <= r.Bottom) continue;
                if (i == route.Length - 1 && link.To.X == r.Left + 5 && link.To.Y >= r.Top && link.To.Y <= r.Bottom) continue;
                Assert.False(Math.Min(a.X, b.X) < r.Right && Math.Max(a.X, b.X) > r.Left &&
                    Math.Min(a.Y, b.Y) < r.Bottom && Math.Max(a.Y, b.Y) > r.Top);
            }
        }
    }
}