using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Media;
using Avalonia.VisualTree;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{

    private TreeViewItem BuildNode(ProjectFileNode node, int depth, bool[] guides, bool last, HashSet<string> expanded,
        bool expandAll, FolderSystem? inherited = null)
    {
        bool activeScene = IsActiveSceneNode(node);
        var binding = node.ExplicitFolderBinding ?? inherited;
        var item = new TreeViewItem { Header = node.IsDirectory ? EditorNativeTreeLayout.Caption(node.Name, depth == 0, binding) : GraphicFileCaption(node),
            Tag = node, IsExpanded = (node.Children.Count > 0 || activeScene) && (expandAll || expanded.Contains(node.Path) || (activeScene && !_previousSceneNodes.Contains(node.Path))) };
        // 自定义引导线已负责缩进；禁用该资源树的 Fluent 原生缩进。
        item.Resources["TreeViewItemIndent"] = 0d;
        _nodes.Add(node.Path, item);
        if (node.Kind == ProjectResourceKind.XyrWorkflow)
            item.ContextRequested += (_, e) =>
            {
                if (e.Handled || !_wb.IsSimulating || !CanOpenToolResource(node)) return;
                if (e.Source is not Control source ||
                    !ReferenceEquals(new[] { source }.Concat(source.GetVisualAncestors().OfType<Control>())
                        .OfType<TreeViewItem>().FirstOrDefault(), item)) return;
                e.Handled = true;
                BuildResourceMenu(node).Open(item);
            };
        if (!node.IsDirectory)
            item.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
            {
                if (e.ClickCount != 2 || e.KeyModifiers != KeyModifiers.None ||
                    !e.GetCurrentPoint(item).Properties.IsLeftButtonPressed || !CanOpenToolResource(node)) return;
                e.Handled = true; _dragPress = null; _dragNode = null;
                string path = node.Path;
                Dispatcher.UIThread.Post(() => OpenCurrentToolNode(path));
            }, RoutingStrategies.Tunnel, true);
        if (item.Header is Control header)
        {
            ToolTip.SetTip(header, node.Path); BindResourceHeader(header, node); BindSceneHeader(header, node, activeScene);
            if (header is Grid grid && grid.Children.OfType<TextBlock>().FirstOrDefault() is { } title)
            {
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                if (node.Kind == ProjectResourceKind.XyrWorkflow && _wb.IsMechanismEnabled(node.Path))
                {
                    title.Text = node.Name + " · 已启用";
                    title.Foreground = new SolidColorBrush(Color.Parse("#C58A32"));
                }
            }
        }
        bool[] next = depth == 0 ? [] : [..guides, !last];
        var children = node.Children.Where(child => _visiblePaths.Contains(child.Path)).ToArray();
        for (int i = 0; i < children.Length; i++)
            item.Items.Add(BuildNode(children[i], depth + 1, next, i == children.Length - 1, expanded, expandAll, binding));
        if (activeScene) AddWorldEntities(item, depth + 1, next);
        if (item.Items.Count == 0) item.IsExpanded = false;
        EditorNativeTreeLayout.Apply(item, depth, guides, last);
        item.PropertyChanged += (_, e) =>
        { if (!_building && e.Property == TreeViewItem.IsExpandedProperty) SetBranchExpansion(item, item.IsExpanded); };
        return item;
    }

    private void OpenCurrentToolNode(string path)
    {
        if (_nodes.TryGetValue(path, out var current) && current.Tag is ProjectFileNode node && CanOpenToolResource(node))
            ToolResourceOpenRequested?.Invoke(node.Path);
        else _wb.Log.Write($"[XYA/打开] 专业资源已改变，请刷新后重试：{path}");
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
