using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal static class TerrainUiGlyphs
{
    public static Control ChevronDown() => EditorSelectionGlyphs.CreateChevronIcon(true);
    public static Control ChevronRight() => EditorSelectionGlyphs.CreateChevronIcon(false);

    public static Control DemFile()
    {
        var icon = Left.LeftSvgIcon.Create("Terrain/terrain-data", 14);
        icon.Fill = EditorTheme.Accent;
        return icon;
    }

}