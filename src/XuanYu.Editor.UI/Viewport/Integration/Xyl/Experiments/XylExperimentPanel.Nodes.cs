using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly EditorCanvas2D _nodeCanvas = new() { SpreadConnections = true };
    private readonly Dictionary<(bool Model, Guid Id), Point> _nodePositions = [];
    private Control _nodeView = null!;
    private Button _tableMode = null!, _nodeMode = null!;
    private bool _showNodes, _nodeSnap = true, _nodesOpened;
    private Control BuildNodes()
    {
        var nav = new Border { Child = new EditorCanvasNavigator(_nodeCanvas), Margin = new Thickness(8),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1) };
        var tools = Line();
        tools.Children.Add(ButtonFor("适应", _nodeCanvas.FitAll));
        tools.Children.Add(ButtonFor("1:1", _nodeCanvas.ResetZoom));
        tools.Children.Add(ButtonFor("自动布局", () => { _nodePositions.Clear(); RefreshNodes(); _nodeCanvas.FitAll(); }));
        tools.Children.Add(ButtonFor("网格", _nodeCanvas.ToggleGrid));
        var snap = ButtonFor("吸附", () => _nodeSnap = !_nodeSnap);
        snap.Click += (_, _) => TopToolRow.Paint(snap, _nodeSnap); TopToolRow.Paint(snap, _nodeSnap); tools.Children.Add(snap);
        tools.Children.Add(ButtonFor("导航", () => nav.IsVisible = !nav.IsVisible));
        var root = new Grid { RowDefinitions = new("Auto,*"), ClipToBounds = true };
        Place(root, tools, 0, 0); Place(root, new Grid { Children = { _nodeCanvas, nav }, ClipToBounds = true }, 1, 0);
        return root;
    }
    private void SwitchNodes(bool value)
    {
        if (_localModelEditor is not null) { _status("请先应用或放弃模型副本编辑。"); return; }
        _showNodes = value; _materialView.Content = value ? _nodeView : _tableMaterials;
        TopToolRow.Paint(_tableMode, !value); TopToolRow.Paint(_nodeMode, value);
        if (value) { RefreshNodes(); if (!_nodesOpened) { _nodesOpened = true; _nodeCanvas.FitAll(); } }
        _status(value ? "实验工作区 · 网格视图" : "实验工作区 · 表格视图");
    }
    private void ResetNodes()
    {
        _localModelEditor = null; _nodesOpened = false; _nodePositions.Clear(); _nodeCards.Clear(); _nodeCanvas.SetConnections([]);
        _nodeCanvas.SetItems([]); SwitchNodes(false);
    }
}