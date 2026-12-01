using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvLayerList
{
    public event Action<Guid>? RowVisibilityRequested, RowDeleteRequested;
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
            ? "M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 8 L8 6 10 8 8 10 Z"
            : "M1 8 Q8 0 15 8 Q8 16 1 8 Z M2 2 L14 14", () => RowVisibilityRequested?.Invoke(item.Id));
        Grid.SetColumn(eye, 1); grid.Children.Add(eye);
        var delete = RowAction("删除此图层", "M3 4 H13 M5 4 V14 H11 V4 M6 2 H10", () => RowDeleteRequested?.Invoke(item.Id));
        Grid.SetColumn(delete, 2); grid.Children.Add(delete);
        var marker = new Border { IsHitTestVisible = false };
        Grid.SetColumnSpan(marker, 3); grid.Children.Add(marker);
        ToolTip.SetTip(row, item.Label + " · 拖动名称或缩略图调整层级");
        return grid;
    }
    private static Button RowAction(string title, string path, Action action)
    {
        var button = new Button { Content = new PathIcon { Width = 14, Height = 14, Data = Geometry.Parse(path) } };
        TopToolRow.StyleButton(button); button.MinWidth = 0; button.MinHeight = 0; button.Height = 22;
        button.Padding = new Thickness(1); button.Background = Brushes.Transparent;
        ToolTip.SetTip(button, title); button.Click += (_, _) => action(); return button;
    }
}