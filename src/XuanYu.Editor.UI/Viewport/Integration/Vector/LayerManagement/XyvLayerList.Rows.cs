using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvLayerList
{
    public event Action<Guid>? RowVisibilityRequested;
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
        var grid = new Grid { ColumnDefinitions = new("*,22") };
        grid.Children.Add(row);
        var eye = new Button { Padding = new Thickness(2), MinWidth = 0, MinHeight = 0,
            Content = new PathIcon { Width = 14, Height = 14, Data = Geometry.Parse(item.Visible
                ? "M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 8 L8 6 10 8 8 10 Z"
                : "M1 8 Q8 0 15 8 Q8 16 1 8 Z M2 2 L14 14") } };
        TopToolRow.StyleButton(eye); eye.MinWidth = 0; eye.MinHeight = 0; eye.Padding = new Thickness(1); ToolTip.SetTip(eye, item.Visible ? "隐藏图层" : "显示图层");
        eye.Click += (_, _) => RowVisibilityRequested?.Invoke(item.Id);
        Grid.SetColumn(eye, 1); grid.Children.Add(eye);
        var marker = new Border { IsHitTestVisible = false };
        Grid.SetColumnSpan(marker, 2); grid.Children.Add(marker);
        ToolTip.SetTip(row, item.Label + " · 拖动名称或缩略图调整层级");
        return grid;
    }
}