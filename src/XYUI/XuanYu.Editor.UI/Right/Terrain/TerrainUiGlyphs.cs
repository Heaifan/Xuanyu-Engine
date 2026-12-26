using Avalonia.Controls;
using Avalonia.Media;
using SvgPath = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class TerrainUiGlyphs
{
    public static Control ChevronDown() => Create("M 2 3 L 5 6 L 8 3");
    public static Control ChevronRight() => Create("M 3 2 L 6 5 L 3 8");

    public static Control DemFile()
    {
        var icon = Left.LeftSvgIcon.Create("Terrain/terrain-data", 14);
        icon.Fill = EditorTheme.Accent;
        return icon;
    }

    private static Control Create(string data) => new SvgPath
    {
        Width = 10,
        Height = 10,
        Stretch = Stretch.Uniform,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Stroke = EditorTheme.TextMuted,
        StrokeThickness = 1.4,
        Data = EditorSvgGeometry.Parse(data)
    };
}