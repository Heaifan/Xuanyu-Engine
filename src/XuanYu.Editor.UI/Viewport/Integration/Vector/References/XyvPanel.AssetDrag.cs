using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private bool OverNavigator(PointerEventArgs e) => _navigatorOverlay.IsVisible &&
        new Rect(_navigatorOverlay.Bounds.Size).Contains(e.GetPosition(_navigatorOverlay));

    private void WireAssetDrag(Button tile, string path)
    {
        IPointer? pointer = null; Point start = default; bool dragged = false; int clicks = 0;
        void Cancel()
        {
            var captured = pointer; pointer = null; dragged = false;
            _canvas.ClearAssetDrop(); if (captured?.Captured == tile) captured.Capture(null);
        }
        tile.AddHandler(InputElement.PointerPressedEvent, (_,e) =>
        {
            if (!ReferenceEquals(Child, _vectorWorkspace) || _animationMode || _canvas.IsWorkspaceGestureActive ||
                !e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed) return;
            tile.Focusable = true; tile.Focus(); pointer = e.Pointer; start = e.GetPosition(tile);
            clicks = e.ClickCount; pointer.Capture(tile); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        tile.AddHandler(InputElement.PointerMovedEvent, (_,e) =>
        {
            if (pointer != e.Pointer) return;
            var delta = e.GetPosition(tile) - start;
            if (!dragged && delta.X*delta.X+delta.Y*delta.Y >= 25)
            {
                try
                {
                    var doc = NewDocument(); ReadLibraryDocument(path, doc);
                    if (doc.Visual is not XyvNativeScene scene) { Cancel(); return; }
                    _canvas.BeginAssetDrop(scene, _document, Path.GetFileNameWithoutExtension(path)); dragged = true;
                }
                catch (Exception error) { Cancel(); _status.Text = error.Message; return; }
            }
            if (dragged) _canvas.UpdateAssetDrop(e.GetPosition(_canvas), !OverNavigator(e));
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        tile.AddHandler(InputElement.PointerReleasedEvent, (sender,e) =>
        {
            if (pointer != e.Pointer || e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed) return;
            bool move = dragged;
            bool valid = move && !OverNavigator(e) && _canvas.TryAssetDrop(e.GetPosition(_canvas), out _);
            XyvPoint point = _canvas.AssetDropPoint;
            Cancel(); e.Handled = true;
            if (!move) Run(() =>
            {
                if (clicks >= 2) { OpenLibraryAsset(path); return; }
                foreach (var card in _localAssets.Children.OfType<Button>())
                    EditorCollectionStyles.PaintAssetCard(card, ReferenceEquals(card, tile));
                _status.Text = $"已选择：{Path.GetFileNameWithoutExtension(path)} · 拖入添加 / 双击编辑";
                LocateGraphicResource(path);
            });
            else if (valid) Run(() =>
            {
                PrepareSourceEdit();
                int index = _document.InsertAsset(_sharedLibrary, _sharedLibrary.GetOrCreateId(path), point, ReferenceOwner);
                Refresh(index); _canvas.Focus(); _status.Text = "XYV · 已放置资产，可撤销。";
            });
        }, RoutingStrategies.Tunnel);
        tile.AddHandler(InputElement.KeyDownEvent, (_,e) =>
        {
            if (pointer is not null && e.Key == Key.Escape) { Cancel(); e.Handled = true; }
        }, RoutingStrategies.Tunnel);
        tile.PointerCaptureLost += (_,_) => { if (pointer is not null) Cancel(); };
        tile.DetachedFromVisualTree += (_,_) => { if (pointer is not null) Cancel(); };
    }
}