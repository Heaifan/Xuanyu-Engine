using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvLayerList
{
    private Guid[] _dragIds = [];
    private Border? _dropMarker;
    private (Guid Id, XyvLayerDrop Drop)? _drop;
    private IPointer? _layerPointer;
    private int _pressedLayer;
    private Point _pressPoint, _dragPoint;
    private readonly DispatcherTimer _layerDragTimer = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private void WireDragGestures()
    {
        AddHandler(PointerMovedEvent, (_, e) => ContinueLayerDrag(e), RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, (_, e) => FinishLayerDrag(e), RoutingStrategies.Tunnel, true);
        PointerCaptureLost += (_, _) => { if (_layerPointer?.Captured != this) ClearDrop(); };
        DetachedFromVisualTree += (_, _) => ClearDrop();
        _layerDragTimer.Tick += (_, _) => ScrollLayerDrag();
    }
    private void BeginLayerDrag(LeftTreeRow row, XyvTreeItem item, PointerPressedEventArgs e)
    {
        if (e.Source is Control c && (c is TextBox || c.GetVisualAncestors().TakeWhile(a => a != row).Any(a => a is TextBox))) return;
        // 左侧折叠区继续由 LeftTreeRow 处理；名称和缩略图从这里启动拖动。
        if (row.Content is not Grid columns || e.GetPosition(columns).X < columns.Children[2].Bounds.Left) return;
        _pressedLayer = item.Index; _pressPoint = _dragPoint = e.GetPosition(this);
        _layerPointer = e.Pointer; e.Pointer.Capture(this); e.Handled = true;
        Focus();
    }
    private void ContinueLayerDrag(PointerEventArgs e)
    {
        if (e.Pointer != _layerPointer || e.Pointer.Captured != this) return;
        _dragPoint = e.GetPosition(this);
        if (_dragIds.Length == 0)
        {
            var delta = _dragPoint - _pressPoint;
            if (delta.X * delta.X + delta.Y * delta.Y < 25) return;
            if (!_selected.Contains(_pressedLayer)) Select(_pressedLayer);
            _dragIds = SelectedIds; _layerDragTimer.Start();
        }
        UpdateDrop(e.GetPosition(_rows)); e.Handled = true;
    }
    private void ScrollLayerDrag()
    {
        if (_dragIds.Length == 0) return;
        double delta = _dragPoint.Y < 24 ? -12 : _dragPoint.Y > Viewport.Height - 24 ? 12 : 0;
        if (delta == 0) return;
        Offset = new Vector(0, Math.Clamp(Offset.Y + delta, 0, Math.Max(0, Extent.Height - Viewport.Height)));
        if (this.TranslatePoint(_dragPoint, _rows) is { } p) UpdateDrop(p);
    }
    private void FinishLayerDrag(PointerReleasedEventArgs e)
    {
        if (e.Pointer != _layerPointer || e.Pointer.Captured != this) return;
        bool dragged = _dragIds.Length > 0; var ids = _dragIds; int index = _pressedLayer;
        if (dragged) UpdateDrop(e.GetPosition(_rows));
        var drop = _drop; ClearDrop(); e.Pointer.Capture(null); e.Handled = true;
        if (!dragged) { Select(index); FocusSelection(); }
        else if (drop is { } d) DropRequested?.Invoke(ids, d.Id, d.Drop);
    }
    private void UpdateDrop(Point p)
    {
        if (_dropMarker is not null) _dropMarker.BorderBrush = null;
        _drop = null; _dropMarker = null;
        if (p.X < 0 || p.X > _rows.Bounds.Width) return;
        var tree = _document!.Tree;
        foreach (var (index, row) in _items)
        {
            if (row.Parent is not Grid grid || grid.Parent is not Border border) continue;
            var b = border.Bounds;
            if (p.Y < b.Y || p.Y >= b.Bottom) continue;
            var item = tree[index]; if (_dragIds.Contains(item.Id)) return;
            double f = (p.Y - b.Y) / Math.Max(1, b.Height);
            var drop = f < .28 ? XyvLayerDrop.Before : f > .72 || item.Kind != "g" && f >= .5
                ? XyvLayerDrop.After : item.Kind == "g" ? XyvLayerDrop.Inside : XyvLayerDrop.Before;
            var marker = (Border)grid.Children[^1];
            marker.BorderThickness = drop == XyvLayerDrop.Before ? new Thickness(0,2,0,0) : drop == XyvLayerDrop.After ? new Thickness(0,0,0,2) : new Thickness(2);
            marker.BorderBrush = EditorTheme.Accent; _dropMarker = marker; _drop = (item.Id, drop);
            return;
        }
    }
    private void ClearDrop()
    {
        if (_dropMarker is not null) _dropMarker.BorderBrush = null;
        _layerDragTimer.Stop(); _dropMarker = null; _drop = null; _dragIds = []; _layerPointer = null;
    }
}