using Avalonia.Media;
using Xunit;
using XuanYu.Editor.UI;

namespace XuanYu.Integration.Tests;

public sealed class test_EditorIconGeometry
{
    [Fact]
    public void RepeatedPaths_ReuseGeometry()
    {
        var first = EditorSvgGeometry.Parse(EditorIconPaths.Delete);
        Assert.Same(first, EditorSvgGeometry.Parse(EditorIconPaths.Delete));
        Assert.NotSame(first, EditorSvgGeometry.Parse(EditorIconPaths.Save));
    }

    [Fact]
    public void ComposedPaths_PreserveApprovedGeometry()
    {
        Assert.Equal("M8 2V14 M2 8H14", EditorIconPaths.Add);
        Assert.Equal("M10 2L18 10L10 18L2 10Z M15 19H23", EditorIconPaths.KeyDelete);
        Assert.Equal("M2 6V14H14V6 M8 11V1 M4 7L8 11L12 7", EditorIconPaths.Import);
        Assert.Equal("M2 2H12L14 4V14H2Z M5 2V6H11V2 M5 11H11 M8 8V14", EditorIconPaths.SaveAs);
        Assert.Equal(StreamGeometry.Parse(EditorIconPaths.Float).Bounds,
            EditorSvgGeometry.Parse(EditorIconPaths.Integer).Bounds);
    }
}
