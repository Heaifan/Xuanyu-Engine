using Avalonia.Controls;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Grid? _projectDockGrid, _projectDockSplit;
    private Control? _projectDockOriginal;
    private int _projectDockRow, _projectDockIndex;
    internal bool IsEntityTool => Child is XysPanel;

    internal bool SetProjectDock(ProjectResourceDock? dock)
    {
        var grid = dock is null ? null : FindProjectDockGrid();
        if (grid is not null && ReferenceEquals(grid, _projectDockGrid)) return true;
        DetachProjectDock();
        if (dock is null) return true;
        if (grid is null) return false;
        int row = Child is XyaPanel ? 1 : 0;
        var original = grid.Children.FirstOrDefault(c => Grid.GetColumn(c) == 0 && Grid.GetRow(c) == row);
        if (original is null) return false;
        _projectDockGrid = grid; _projectDockOriginal = original; _projectDockRow = row;
        _projectDockIndex = grid.Children.IndexOf(original);
        var split = _projectDockSplit = new Grid { RowDefinitions = new("*,6,*") };
        grid.Children.Remove(original);
        Grid.SetRow(dock, 0); Grid.SetColumn(dock, 0);
        Grid.SetRow(original, 2);
        var divider = new GridSplitter { ResizeDirection = GridResizeDirection.Rows,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
        Grid.SetRow(divider, 1);
        split.Children.Add(dock); split.Children.Add(divider); split.Children.Add(original);
        Grid.SetRow(split, row); grid.Children.Insert(_projectDockIndex, split);
        return true;
    }

    private Grid? FindProjectDockGrid()
    {
        if (Child is XyaPanel assets) return assets;
        if (Child is XysPanel entity && entity.Child is Grid root) return root.Children.OfType<Grid>().FirstOrDefault();
        if (ReferenceEquals(Child, _vectorWorkspace)) return _body.Children.OfType<Grid>().FirstOrDefault();
        return null;
    }

    private void DetachProjectDock()
    {
        if (_projectDockGrid is not { } grid || _projectDockSplit is not { } split || _projectDockOriginal is not { } original) return;
        split.Children.Clear(); grid.Children.Remove(split);
        Grid.SetRow(original, _projectDockRow); grid.Children.Insert(_projectDockIndex, original);
        _projectDockGrid = _projectDockSplit = null; _projectDockOriginal = null;
    }
}