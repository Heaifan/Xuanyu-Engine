using Avalonia.Controls;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private (ColumnDefinition Definition, GridLength Width, double Minimum)[]? _maximizedColumns;
    private (RowDefinition Definition, GridLength Height, double Minimum)[]? _maximizedRows;
    private (Control Control, bool Visible)[]? _maximizedControls;
    private (PageId Page, bool Entity, bool Lab, bool Workflow) _maximizedWorkspace;
    private bool WorkspaceMaximized => _maximizedColumns is not null;

    private (PageId, bool, bool, bool) CurrentWorkspace() =>
        (_wb.CurrentId, IsWorldEntityView, IsSimulationLabView, IsWorkflowView);

    private void ToggleWorkspaceMaximize(Grid workspace)
    {
        if (WorkspaceMaximized) { RestoreWorkspaceMaximize(); return; }
        _maximizedWorkspace = CurrentWorkspace();
        _maximizedColumns = workspace.ColumnDefinitions.Select((column, index) => (column, index))
            .Where(item => item.index != 2)
            .Select(item => (item.column, item.column.Width, item.column.MinWidth)).ToArray();
        _maximizedRows = workspace.RowDefinitions.Skip(1)
            .Select(row => (row, row.Height, row.MinHeight)).ToArray();
        _maximizedControls = workspace.Children.OfType<Control>()
            .Where(control => Grid.GetRow(control) > 0 || ReferenceEquals(control, _leftPanel) ||
                ReferenceEquals(control, _leftPanelSplitter) || ReferenceEquals(control, _rightPanelSplitter) ||
                ReferenceEquals(control, _normalToolsLayout[1]))
            .Select(control => (control, control.IsVisible)).ToArray();
        foreach (var (column, _, _) in _maximizedColumns)
        { column.MinWidth = 0; column.Width = new GridLength(0); }
        foreach (var (row, _, _) in _maximizedRows)
        { row.MinHeight = 0; row.Height = new GridLength(0); }
        foreach (var (control, _) in _maximizedControls) control.IsVisible = false;
    }

    private void RestoreMaximizeOnWorkspaceChange()
    {
        if (WorkspaceMaximized && _maximizedWorkspace != CurrentWorkspace()) RestoreWorkspaceMaximize();
    }

    private void RestoreWorkspaceMaximize()
    {
        foreach (var (column, width, minimum) in _maximizedColumns!)
        { column.Width = width; column.MinWidth = minimum; }
        foreach (var (row, height, minimum) in _maximizedRows!)
        { row.Height = height; row.MinHeight = minimum; }
        foreach (var (control, visible) in _maximizedControls!) control.IsVisible = visible;
        _maximizedColumns = null; _maximizedRows = null; _maximizedControls = null;
    }
}