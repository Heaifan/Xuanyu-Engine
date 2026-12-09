using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C02A
{
    [Fact]
    public void NegativeNodeCoordinatesRouteBetweenDistinctPropertyAndParameterPorts()
    {
        XylLinkArea[] nodes = [new(-400, -200, -180, -118), new(-90, -240, 130, -158)];
        XylLinkEndpoints[] links = [new(new(-185, -155), new(-85, -195)), new(new(-185, -131), new(-85, -171))];
        var routes = XylMathLinkRouting.Arrange(links, nodes);
        Assert.Equal(links.Length, routes.Length);
        for (int i = 0; i < links.Length; i++)
        {
            Assert.True(routes[i].Length >= 2);
            Assert.Equal(links[i].From, routes[i][0]);
            Assert.Equal(links[i].To, routes[i][^1]);
        }
        Assert.NotEqual(routes[0][0], routes[1][0]);
        Assert.NotEqual(routes[0][^1], routes[1][^1]);
    }
}