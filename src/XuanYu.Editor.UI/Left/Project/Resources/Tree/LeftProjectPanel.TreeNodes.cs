using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{

    private TreeViewItem BuildNode(ProjectFileNode node, int depth, bool[] guides, bool last, HashSet<string> expanded, bool expandAll)
    {
        bool activeScene = IsActiveSceneNode(node);
        var item = new TreeViewItem { Header = node.IsDirectory ? EditorNativeTreeLayout.Caption(node.Name, depth == 0) : GraphicFileCaption(node),
            Tag = node, IsExpanded = (node.Children.Count > 0 || activeScene) && (expandAll || expanded.Contains(node.Path) || (activeScene && !_previousSceneNodes.Contains(node.Path))) };
        _nodes.Add(node.Path, item);
        if (item.Header is Control header)
        {
            ToolTip.SetTip(header, node.Name); BindResourceHeader(header, node); BindSceneHeader(header, node, activeScene);
            if (header is Grid grid && grid.Children.OfType<TextBlock>().FirstOrDefault() is { } title) title.TextTrimming = TextTrimming.None;
        }
        bool[] next = depth == 0 ? [] : [..guides, !last];
        var children = node.Children.Where(child => _visiblePaths.Contains(child.Path)).ToArray();
        for (int i = 0; i < children.Length; i++)
            item.Items.Add(BuildNode(children[i], depth + 1, next, i == children.Length - 1, expanded, expandAll));
        if (activeScene) AddWorldEntities(item, depth + 1, next);
        if (item.Items.Count == 0) item.IsExpanded = false;
        EditorNativeTreeLayout.Apply(item, depth, guides, last);
        item.PropertyChanged += (_, e) =>
        { if (!_building && e.Property == TreeViewItem.IsExpandedProperty) SetBranchExpansion(item, item.IsExpanded); };
        return item;
    }

    private static Control FileCaption(string name)
    {
        var title = new TextBlock { Text = name, FontSize = EditorControlStyles.FontSize,
            TextTrimming = TextTrimming.None, VerticalAlignment = VerticalAlignment.Center };
        var row = new Grid { ColumnDefinitions = new("21,*") };
        row.Children.Add(LeftSvgIcon.Create(LeftSvgIcon.ForFileName(name)));
        Grid.SetColumn(title, 1); row.Children.Add(title);
        return row;
    }
}