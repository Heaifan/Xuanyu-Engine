using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftTreeRow : Button
{
    private static readonly FontFamily TreeFont = new("Microsoft YaHei UI");
    private readonly TextBlock _title;
    private readonly Avalonia.Controls.Shapes.Path _icon;
    private readonly IBrush _normalIconStroke;
    private readonly FontWeight _normalWeight;
    private readonly LeftTreeNode _node;
    public event Action? ExpandRequested;

    public LeftTreeRow(LeftTreeNode node, int depth,
        bool[] continuations, bool isLast, Control? thumbnail = null)
    {
        _node = node;
        EditorContainerStyles.ApplyTreeRow(this);
        _normalWeight = node.Item is null
            ? depth == 0 ? FontWeight.Bold : FontWeight.SemiBold
            : FontWeight.Normal;
        _title = new TextBlock
        {
            Text = node.Title,
            FontFamily = TreeFont,
            FontSize = EditorControlStyles.FontSize,
            FontWeight = _normalWeight,
            Foreground = EditorTheme.TextMain,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        bool isLeaf = node.Children.Count == 0;
        var columns = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(
                isLeaf ? "Auto,5,21,*" : "Auto,17,21,*"),
            Children = { new LeftTreeGuide(depth, continuations, isLast, isLeaf) }
        };
        Control expander = isLeaf ? new Border { Width = 5 } : CreateExpander(node);
        Grid.SetColumn(expander, 1);
        columns.Children.Add(expander);
        _icon = LeftSvgIcon.Create(node.Icon);
        _normalIconStroke = _icon.Stroke!;
        Control visual = thumbnail ?? _icon;
        visual.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(visual, 2);
        columns.Children.Add(visual);
        Grid.SetColumn(_title, 3);
        columns.Children.Add(_title);
        Content = columns;
    }

    private Border CreateExpander(LeftTreeNode node)
    {
        var arrow = new Border
        {
            Background = Brushes.Transparent,
            Child = LeftSvgIcon.Create(node.IsExpanded
                ? "Controls/chevron-down" : "Controls/chevron-right", 12)
        };
        arrow.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(arrow).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            ExpandRequested?.Invoke();
        };
        return arrow;
    }

    public void Refresh(bool selected)
    {
        EditorContainerStyles.PaintTreeRow(this, selected);
        _title.Foreground = selected ? EditorTheme.Accent : EditorTheme.TextMain;
        _title.FontWeight = selected ? FontWeight.SemiBold : _normalWeight;
        _title.Opacity = _node.Item?.Visible == false ? 0.55 : 1;
        _icon.Stroke = selected ? EditorTheme.Accent : _normalIconStroke;
    }
}