using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvLayerList
{
    public event Action<Guid>? RowVisibilityRequested, RowLockRequested;
    public event Action<Guid[], Guid, XyvLayerDrop>? DropRequested;
    public event Action? SoloRequested;
    public void SelectIds(IEnumerable<Guid> ids)
    {
        var indices = ids.Select(_document!.IndexOf).Where(i => i >= 0).Distinct().ToArray();
        int primary = indices.FirstOrDefault(-1);
        if (SelectedIndex == primary && _selected.SetEquals(indices)) { ScrollToSelection(); return; }
        _selected.Clear(); _selected.UnionWith(indices); SelectedIndex = primary;
        if (indices.Any(i => !_items.ContainsKey(i)))
        { foreach (int i in indices) Reveal(i); Rebuild(); }
        else PaintSelection();
        SelectionChanged?.Invoke(SelectedIndex); ScrollToSelection();
    }
    private void ScrollToSelection()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (!_items.TryGetValue(SelectedIndex, out var row) || row.Parent is not Grid grid || grid.Parent is not Border border) return;
            double y = Offset.Y;
            if (border.Bounds.Y < y) y = border.Bounds.Y;
            else if (border.Bounds.Bottom > y + Viewport.Height) y = border.Bounds.Bottom - Viewport.Height;
            Offset = new Vector(0, Math.Clamp(y, 0, Math.Max(0, Extent.Height - Viewport.Height)));
        }, Avalonia.Threading.DispatcherPriority.Loaded);
    }
    private Grid LayerRow(LeftTreeRow row, XyvTreeItem item)
    {
        var grid = new Grid { ColumnDefinitions = new("*,22,22") };
        grid.Children.Add(row);
        var eye = RowAction(item.Visible ? "隐藏图层" : "显示图层", item.Visible
            ? "M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 8 A2 2 0 1 0 10 8 A2 2 0 1 0 6 8"
            : "M1 8 Q8 0 15 8 Q8 16 1 8 Z M2 2 L14 14", () => RowVisibilityRequested?.Invoke(item.Id));
        Grid.SetColumn(eye, 1); grid.Children.Add(eye);
        bool locked = _document!.IsLayerLocked(item.Index), own = _document.IsLayerDirectlyLocked(item.Index);
        var guard = RowAction(own ? "解锁图层" : locked ? "由父级锁定" : "锁定图层", locked
            ? "M3 7 H13 V15 H3 Z M5 7 V4 A3 3 0 0 1 11 4 V7 M8 10 V12"
            : "M3 7 H13 V15 H3 Z M5 7 V4 A3 3 0 0 1 11 4 M8 10 V12", () => RowLockRequested?.Invoke(item.Id));
        Grid.SetColumn(guard, 2); grid.Children.Add(guard);
        var marker = new Border { IsHitTestVisible = false };
        Grid.SetColumnSpan(marker, 3); grid.Children.Add(marker);
        ToolTip.SetTip(row, item.Label + (locked ? " · 已锁定" : " · 拖动调整层级"));
        return grid;
    }
    private static Button RowAction(string title, string path, Action action)
    {
        var icon = new Path { Data=StreamGeometry.Parse(path), Width=14, Height=14, Stroke=EditorTheme.TextSub,
            StrokeThickness=1.2, Stretch=Stretch.Uniform, Fill=Brushes.Transparent };
        var button = new Button { Content = icon };
        TopToolRow.StyleButton(button); button.MinWidth=0; button.MinHeight=0; button.Height=22;
        button.Padding=new Thickness(1); button.Background=Brushes.Transparent; button.BorderBrush=Brushes.Transparent;
        button.HorizontalContentAlignment=HorizontalAlignment.Center; button.VerticalContentAlignment=VerticalAlignment.Center;
        ToolTip.SetTip(button,title); Avalonia.Automation.AutomationProperties.SetName(button,title);
        button.Click+=(_,_)=>action(); return button;
    }
}