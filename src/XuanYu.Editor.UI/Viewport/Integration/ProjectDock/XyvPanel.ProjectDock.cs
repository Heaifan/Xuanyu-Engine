using Avalonia.Controls;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Grid? _projectDockGrid, _projectDockSplit;
    private Control? _projectDockOriginal;
    private LeftProjectPanel? _graphicsTree;
    private ProjectResourceDock? _graphicsDock;
    private XyaPanel? _dockedAssetPanel;
    private XylPanel? _dockedLabPanel;
    private ProjectResourceDock? _labDock;
    private int _projectDockRow, _projectDockIndex;
    private bool _showGraphicTiles;
    internal bool IsEntityTool => Child is XysPanel;
    internal bool IsVectorTool => _projectResources is not null && ReferenceEquals(Child, _vectorWorkspace);

    internal bool SetProjectDock(ProjectResourceDock? dock)
    {
        if (IsEntityTool) { DetachProjectDock(); return true; }
        if (dock is not null && IsVectorTool && ReferenceEquals(dock, _graphicsDock)) return true;
        if (dock is not null && Child is XyaPanel current && ReferenceEquals(current, _dockedAssetPanel)) return true;
        if (dock is not null && Child is XylPanel lab && ReferenceEquals(lab, _dockedLabPanel) && ReferenceEquals(dock, _labDock)) return true;
        DetachProjectDock();
        if (dock is null) return true;
        if (Child is XylPanel panel)
        {
            _dockedLabPanel = panel; _labDock = dock; panel.SetResourceDock(dock); return true;
        }
        if (IsVectorTool)
        {
            _graphicsDock = dock; _graphicsTree = dock.Commands;
            _leftMode.Content = null;
            dock.AttachGraphics(_library, _libraryMotionChoice, () => Run(() => RefreshLibrary(true)), _showGraphicTiles);
            _leftMode.Content = dock;
            _graphicsTree.ResourceSelectionChanged += OnGraphicsSelection;
            OnGraphicsSelection(); return true;
        }
        if (Child is not XyaPanel assets) return false;
        var original = assets.Children.FirstOrDefault(c => Grid.GetColumn(c) == 0 && Grid.GetRow(c) == 1);
        if (original is null) return false;
        _projectDockGrid = assets; _projectDockOriginal = original; _projectDockRow = 1;
        _projectDockIndex = assets.Children.IndexOf(original);
        var split = _projectDockSplit = new Grid { RowDefinitions = new("*") };
        assets.Children.Remove(original);
        Grid.SetRow(dock, 0); Grid.SetColumn(dock, 0); split.Children.Add(dock);
        Grid.SetRow(split, 1); assets.Children.Insert(_projectDockIndex, split);
        _dockedAssetPanel = assets; assets.BindProjectTree(dock.Commands);
        return true;
    }
    private void OnGraphicsSelection()
    {
        if (_graphicsTree?.IsLocatingToolResource == true) return;
        _libraryPage = 0; Run(() => RefreshLibrary(true));
    }
    private void DetachProjectDock()
    {
        _dockedLabPanel?.SetResourceDock(null); _dockedLabPanel = null; _labDock = null;
        if (_graphicsTree is not null) _graphicsTree.ResourceSelectionChanged -= OnGraphicsSelection;
        _graphicsTree = null;
        if (_graphicsDock is { } dock)
        {
            _showGraphicTiles = dock.ShowingThumbnails;
            dock.DetachGraphics(); _leftMode.Content = null; _graphicsDock = null;
            _leftMode.Content = _library;
        }
        _dockedAssetPanel?.BindProjectTree(null); _dockedAssetPanel = null;
        if (_projectDockGrid is not { } grid || _projectDockSplit is not { } split || _projectDockOriginal is not { } original) return;
        split.Children.Clear(); grid.Children.Remove(split);
        Grid.SetRow(original, _projectDockRow); grid.Children.Insert(_projectDockIndex, original);
        _projectDockGrid = _projectDockSplit = null; _projectDockOriginal = null;
    }
}