using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed class ResourceBrowserTreeRow : Border
{
    private bool _selected;
    internal event Action? Selected, ExpandToggled, RowDoubleTapped;

    internal ResourceBrowserTreeRow(ResourceBrowserTree.Node node, int depth, bool[] guides, bool last, bool selected)
    {
        Tag = node.Key;
        Height = EditorContainerStyles.TreeRowHeight;
        SetSelected(selected);
        bool leaf = node.Children.Count == 0;
        var cells = new Grid { ColumnDefinitions = new(leaf ? "Auto,5,*" : "Auto,17,*"),
            Children = { new LeftTreeGuide(depth, guides, last, leaf) } };
        if (!leaf)
        {
            var expander = new Button { MinWidth = 0, MinHeight = 0, Width = 17, Height = Height,
                Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Content = LeftSvgIcon.Create(node.Expanded ? "Controls/chevron-down" : "Controls/chevron-right", 12) };
            expander.Resources["ButtonBackgroundPointerOver"] = Brushes.Transparent;
            expander.Click += (_, e) => { ExpandToggled?.Invoke(); e.Handled = true; };
            Grid.SetColumn(expander, 1); cells.Children.Add(expander);
        }
        var caption = node.Target is { IsDirectory: true }
            ? EditorNativeTreeLayout.Caption(node.Label, depth == 0, node.Binding) : AssetCaption(node);
        ToolTip.SetTip(caption, node.Tip.Length == 0 ? node.Label : node.Tip);
        Grid.SetColumn(caption, 2); cells.Children.Add(caption); Child = cells;
        PointerEntered += (_, _) => SetSelected(_selected);
        PointerExited += (_, _) => SetSelected(_selected);
        PointerPressed += (_, _) => Selected?.Invoke();
        AddHandler(InputElement.DoubleTappedEvent, (_, e) => { RowDoubleTapped?.Invoke(); e.Handled = true; });
    }

    internal void SetSelected(bool selected)
    {
        _selected = selected;
        EditorNativeTreeLayout.PaintRow(this, selected);
    }

    private static Control AssetCaption(ResourceBrowserTree.Node node)
    {
        var icon = node.File is { } file ? LeftSvgIcon.CreateFile(file) : CategoryIcon(node.Key);
        var label = new TextBlock { Text = node.Label, FontSize = EditorControlStyles.FontSize,
            FontWeight = node.File is null ? FontWeight.SemiBold : FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        Grid.SetColumn(label, 1);
        return new Grid { ColumnDefinitions = new("21,*"), Children = { icon, label } };
    }

    private static Control CategoryIcon(string key)
    {
        var (path, color) = key switch
        {
            "property" or "valueType" => ("Types/tag", "#6479BA"),
            "component" or "XyrWorkflow" => ("Types/blocks", "#C58A32"),
            "template" or "base" or "composite" or "XysAsset" => ("Types/box", "#0D9488"),
            "objects" or "XylObject" => ("Types/xyl-object", "#2868B2"),
            "models" or "XylModel" or "XylCompositeModel" => ("Types/model", "#2868B2"),
            "experiments" or "XylExperiment" => ("Types/data", "#2868B2"),
            "Vector" or "Image" => ("Types/image", "#CE462C"),
            "Scene" => ("Nodes/scene", "#6479BA"),
            _ => ("Nodes/file", "#58738D")
        };
        var icon = LeftSvgIcon.Create(path);
        icon.Stroke = new SolidColorBrush(Color.Parse(color));
        return icon;
    }
}
