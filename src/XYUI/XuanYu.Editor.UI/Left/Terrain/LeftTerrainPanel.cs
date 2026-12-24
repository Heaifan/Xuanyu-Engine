using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftTerrainPanel : StackPanel
{
    private readonly Workbench _wb;
    private readonly Border _mapRow;
    private readonly Border _demRow;
    private readonly Control _chevron;
    private readonly RotateTransform _chevronRotation = new();
    private readonly TextBlock _mapText = new() { FontSize = EditorFontStyles.Secondary, FontFamily = EditorFontStyles.Ui };
    private readonly TextBlock _demText = new()
    { FontSize = EditorFontStyles.Secondary, FontFamily = EditorFontStyles.Ui, TextTrimming = TextTrimming.CharacterEllipsis };
    private bool _expanded = true;

    public LeftTerrainPanel(Workbench wb)
    {
        _wb = wb;
        Spacing = 0;
        _mapText.VerticalAlignment = VerticalAlignment.Center;
        _demText.VerticalAlignment = VerticalAlignment.Center;
        _chevron = LeftSvgIcon.Create("Controls/chevron-down", 12);
        _mapRow = BuildMapRow();
        _demRow = BuildDemRow();
        Children.Add(_mapRow);
        Children.Add(_demRow);
        BuildDatasetTree();
        ContextMenu = CreateTerrainMenu();
        Refresh();
    }

    public void Refresh()
    {
        RefreshDatasetTree();
        _mapText.Text = _wb.TerrainMultiSourceLabel is null
            ? _wb.TerrainMap.Name : "NASADEM 多瓦片地形";
        string name = _wb.TerrainNodeText;
        _demText.Text = name.Length > 27
            ? $"{name[..12]}…{name[^14..]}" : name;
        ToolTip.SetTip(_demRow, _wb.TerrainMultiSourceLabel ?? _wb.TerrainSourcePath ?? name);
        EditorNativeTreeLayout.PaintRow(_mapRow, !_wb.TerrainSelected);
        EditorNativeTreeLayout.PaintRow(_demRow, _wb.TerrainSelected);
        _mapText.Foreground = !_wb.TerrainSelected ? EditorTheme.Accent : EditorTheme.TextMain;
        _demText.Foreground = _wb.TerrainSelected ? EditorTheme.Accent : EditorTheme.TextMain;
        FilterRows();
    }
}
