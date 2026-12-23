using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed class ResourceBrowserTreeRow : Border
{
    private bool _selected;
    internal event Action? Selected, ExpandToggled, RowDoubleTapped;

    internal ResourceBrowserTreeRow(ResourceBrowserTree.Node node, int depth, bool[] guides, bool last, bool selected)
    {
        Tag = node.Key; Height = 24; Padding = new Thickness(0);
        SetSelected(selected);
        var cells = new Grid { ColumnDefinitions = new($"Auto,12,18,*"), Height = 24 };
        var guide = new GuideLines(depth, guides, last, node.Children.Count > 0, node.Expanded) { IsHitTestVisible = false };
        Grid.SetColumnSpan(guide, 4); cells.Children.Add(guide);
        Place(cells, new Border { Width = depth * 5 + 5 }, 0);
        if (node.Children.Count > 0)
        {
            var expander = new Button { Width = 12, Height = 24, MinWidth = 0, MinHeight = 0,
                Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Content = new TextBlock { Text = "›", FontSize = 12,
                    RenderTransform = node.Expanded ? new RotateTransform(90) : null,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            expander.Resources["ButtonBackgroundPointerOver"] = Brushes.Transparent;
            expander.Click += (_, e) => { ExpandToggled?.Invoke(); e.Handled = true; };
            Place(cells, expander, 1);
        }
        Place(cells, node.File is null ? LeftSvgIcon.Create("Nodes/folder") : LeftSvgIcon.CreateFile(node.File), 2);
        var label = new TextBlock { Text = node.Label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis };
        ToolTip.SetTip(label, node.Tip.Length == 0 ? node.Label : node.Tip);
        Place(cells, label, 3); Child = cells;
        PointerEntered += (_, _) => PaintBackground();
        PointerExited += (_, _) => PaintBackground();
        PointerPressed += (_, _) => Selected?.Invoke();
        AddHandler(InputElement.DoubleTappedEvent, (_, e) => { RowDoubleTapped?.Invoke(); e.Handled = true; });
    }

    internal void SetSelected(bool selected)
    {
        _selected = selected;
        PaintBackground();
    }

    private void PaintBackground() => Background = _selected ? EditorTheme.AccentSoft :
        IsPointerOver ? EditorTheme.Hover : Brushes.Transparent;

    private static void Place(Grid grid, Control control, int column)
    { Grid.SetColumn(control, column); grid.Children.Add(control); }
    private sealed class GuideLines(int depth, bool[] guides, bool last, bool hasChildren, bool expanded) : Control
    {
        public override void Render(DrawingContext context)
        {
            var pen = new Pen(EditorTheme.Border, 1);
            double center = Bounds.Height / 2;
            double x = depth * 5 + 11;
            // Root siblings have no visible parent; ancestor trunks belong to their parent column.
            for (int i = 1; i < guides.Length; i++)
                if (guides[i])
                    context.DrawLine(pen, new Point(i * 5 + 6, 0), new Point(i * 5 + 6, Bounds.Height));
            if (depth > 0)
            {
                double parentX = x - 5;
                context.DrawLine(pen, new Point(parentX, 0), new Point(parentX, last ? center : Bounds.Height));
                context.DrawLine(pen, new Point(parentX, center), new Point(hasChildren ? x - 3 : x + 6, center));
            }
            if (hasChildren && expanded)
                context.DrawLine(pen, new Point(x, center + 5), new Point(x, Bounds.Height));
        }
    }
}