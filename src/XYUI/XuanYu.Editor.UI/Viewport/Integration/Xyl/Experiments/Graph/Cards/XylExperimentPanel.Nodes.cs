using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly EditorCanvas2D _nodeCanvas = new() { SpreadConnections = true, BackgroundContextMenu = true };
    private readonly Dictionary<(bool Model, Guid Id), Point> _nodePositions = [];
    private Control _nodeView = null!;
    private Button _tableMode = null!, _nodeMode = null!, _maximizeNodes = null!;
    private bool _showNodes, _nodeSnap = true, _nodesOpened;

    private Control BuildNodes()
    {
        WireNodeCommands();
        var nav = new Border { Child = new EditorCanvasNavigator(_nodeCanvas), Margin = new Thickness(EditorSpacing.Md),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1) };
        var tools = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(EditorSpacing.Xs) };
        tools.Children.Add(ExperimentTool("缩小", EditorIconPaths.Minus, () => _nodeCanvas.ZoomBy(1 / 1.2), iconOnly: true));
        var zoom = Label("100%"); zoom.FontSize = 12; zoom.Margin = new Thickness(0);
        _nodeCanvas.ViewChanged += () => zoom.Text = $"{_nodeCanvas.ZoomPercent:0}%";
        tools.Children.Add(zoom);
        tools.Children.Add(ExperimentTool("放大", EditorIconPaths.Add, () => _nodeCanvas.ZoomBy(1.2), iconOnly: true));
        tools.Children.Add(ButtonFor("1:1", _nodeCanvas.ResetZoom));
        tools.Children.Add(ButtonFor("适应", _nodeCanvas.FitAll));
        tools.Children.Add(ButtonFor("自动布局", () => { _nodePositions.Clear(); RefreshNodes(); _nodeCanvas.ResetViewAtOrigin(); AutoSaveExperiment(); }));
        AddNodeToggle(tools, "网格", _nodeCanvas.ToggleGrid, () => _nodeCanvas.GridVisible);
        AddNodeToggle(tools, "吸附", () => _nodeSnap = !_nodeSnap, () => _nodeSnap);
        AddNodeToggle(tools, "导航", () => nav.IsVisible = !nav.IsVisible, () => nav.IsVisible);
        _maximizeNodes = ButtonFor("最大化", ToggleNodeMaximum); tools.Children.Add(_maximizeNodes);
        foreach (var child in tools.Children)
        {
            child.Margin = new Thickness(0, 0, EditorSpacing.Xs, EditorSpacing.Xs);
            if (child is Button button) button.Height = button.MinHeight = 28;
        }
        var root = new Grid { RowDefinitions = new("Auto,*"), ClipToBounds = true };
        Place(root, tools, 0, 0);
        Place(root, new Grid { Children = { _nodeCanvas, nav }, ClipToBounds = true }, 1, 0);
        return root;
    }

    private static void AddNodeToggle(Panel tools, string name, Action toggle, Func<bool> state)
    {
        var button = ButtonFor(name, toggle);
        button.Click += (_, _) => TopToolRow.Paint(button, state());
        TopToolRow.Paint(button, state()); tools.Children.Add(button);
    }

    private void SwitchNodes(bool value)
    {
        if (_localModelEditor is not null || _localObjectEditor is not null)
        { _status("请先应用或放弃实验副本编辑。"); return; }
        CancelNodeWire();
        CaptureMaterialRatio(); _showNodes = value;
        if (_workspaceMode == WorkspaceMode.Results) _workspaceMode = WorkspaceMode.Prepare;
        _materialView.Content = value ? _nodeView : _tableMaterials;
        ApplyMaterialLayout();
        TopToolRow.Paint(_tableMode, !value); TopToolRow.Paint(_nodeMode, value);
        if (value)
        {
            if (!_nodesOpened) _nodeCanvas.ResetViewAtOrigin();
            RefreshNodes();
            if (!_nodesOpened)
            {
                _nodesOpened = true;
                Dispatcher.UIThread.Post(() => { if (_showNodes && _nodesOpened) _nodeCanvas.ResetViewAtOrigin(); }, DispatcherPriority.Loaded);
            }
        }
        _status(value ? "实验工作区 · 网格视图" : "实验工作区 · 表格视图"); AutoSaveExperiment();
    }

    private void ResetNodes()
    {
        _localModelEditor = null; _nodeClipboard = null; _clipboardPositions.Clear(); _selectedNodes.Clear(); SwitchNodes(false); _nodesOpened = false;
        _tableRatio = .4; _graphRatio = .7; _workspaceMode = WorkspaceMode.Prepare; ApplyMaterialLayout();
        _nodePositions.Clear(); _nodeCards.Clear(); _nodeTargets.Clear(); _nodeWires.Clear(); _nodeCanvas.SetConnections([]);
        _nodeCanvas.SetItems([]); _nodeCanvas.ResetViewAtOrigin();
    }
}