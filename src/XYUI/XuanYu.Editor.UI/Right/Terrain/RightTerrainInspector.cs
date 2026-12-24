using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightTerrainInspector : Border
{
    private readonly Workbench _wb;
    private readonly StackPanel _rows = new()
    {
        Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, 5)
    };
    private bool _showMapInfo = true;
    private bool _showHeightField = true;
    private bool _showSource = true;
    private bool _showContours = true;

    public RightTerrainInspector(Workbench wb)
    {
        _wb = wb;
        Background = EditorTheme.PanelBg;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(1);
        CornerRadius = EditorControlStyles.Radius;

        var root = new Grid { RowDefinitions = new($"*,{EditorContainerStyles.StatusHeight}") };
        var footer = new Border
        {
            Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(10, 0),
            Child = new TextBlock
            {
                Text = "地形数据",
                FontSize = 11,
                Foreground = EditorTheme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        var scroll = EditorInspectorStyles.Scroll(_rows);
        Grid.SetRow(footer, 1);
        root.Children.Add(scroll);
        root.Children.Add(footer);
        Child = root;
    }
}