using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Grid? _projectDockGrid, _projectDockSplit;
    private Control? _projectDockOriginal;
    private LeftProjectPanel? _graphicsTree;
    private XyaPanel? _dockedAssetPanel;
    private int _projectDockRow, _projectDockIndex;
    internal bool IsEntityTool => Child is XysPanel;

    internal bool SetProjectDock(ProjectResourceDock? dock)
    {
        if (Child is XysPanel) { DetachProjectDock(); return true; }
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
        split.Children.Add(dock);
        if (Child is XyaPanel assets)
        {
            split.RowDefinitions = new("*");
            _dockedAssetPanel = assets;
        }
        else
        {
            Grid.SetRow(original, 2);
            var divider = Split(GridResizeDirection.Rows); Grid.SetRow(divider, 1);
            split.Children.Add(divider); split.Children.Add(original);
        }
        Grid.SetRow(split, row); grid.Children.Insert(_projectDockIndex, split);
        if (_dockedAssetPanel is not null) _dockedAssetPanel.BindProjectTree(dock.Commands);
        if (ReferenceEquals(Child, _vectorWorkspace))
        {
            _graphicsTree = dock.Commands;
            _graphicsTree.ResourceSelectionChanged += OnGraphicsSelection;
            OnGraphicsSelection();
        }
        return true;
    }

    private void OnGraphicsSelection()
    {
        if (_graphicsTree?.IsLocatingToolResource == true) return;
        _libraryPage = 0; Run(RefreshLibrary);
    }

    private Grid? FindProjectDockGrid()
    {
        if (Child is XyaPanel assets) return assets;
        if (ReferenceEquals(Child, _vectorWorkspace)) return _body.Children.OfType<Grid>().FirstOrDefault();
        return null;
    }

    private void DetachProjectDock()
    {
        _dockedAssetPanel?.BindProjectTree(null); _dockedAssetPanel = null;
        if (_graphicsTree is not null) _graphicsTree.ResourceSelectionChanged -= OnGraphicsSelection;
        _graphicsTree = null;
        if (_projectDockGrid is not { } grid || _projectDockSplit is not { } split || _projectDockOriginal is not { } original) return;
        split.Children.Clear(); grid.Children.Remove(split);
        Grid.SetRow(original, _projectDockRow); grid.Children.Insert(_projectDockIndex, original);
        _projectDockGrid = _projectDockSplit = null; _projectDockOriginal = null;
    }
}