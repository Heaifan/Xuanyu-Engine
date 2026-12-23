using Avalonia;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private ColumnDefinition? _leftPanelColumn, _rightPanelColumn;
    private GridSplitter? _leftPanelSplitter, _rightPanelSplitter;
    private double _leftPanelWidth = 260, _rightPanelWidth = 248;
    private bool _leftPanelCollapsed, _rightPanelCollapsed;

    private void ToggleSidePanel(bool left)
    {
        var column = left ? _leftPanelColumn : _rightPanelColumn;
        if (column is null) return;
        bool collapsed = left ? _leftPanelCollapsed : _rightPanelCollapsed;
        if (!collapsed && column.ActualWidth > 0)
        {
            if (left) _leftPanelWidth = column.ActualWidth;
            else _rightPanelWidth = column.ActualWidth;
        }
        collapsed = !collapsed;
        if (left) _leftPanelCollapsed = collapsed;
        else _rightPanelCollapsed = collapsed;
        var splitter = left ? _leftPanelSplitter : _rightPanelSplitter;
        var width = left ? _leftPanelWidth : _rightPanelWidth;
        var minimum = left ? 180d : 190d;
        column.MinWidth = collapsed ? 0 : minimum;
        column.Width = new GridLength(collapsed ? 0 : Math.Max(width, minimum));
        if (splitter is not null) splitter.IsVisible = !collapsed;
        if (left) _leftPanel.IsVisible = !collapsed;
    }
}
