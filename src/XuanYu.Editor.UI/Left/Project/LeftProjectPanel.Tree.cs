using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;
namespace XuanYu.Editor.UI.Left;
internal sealed partial class LeftProjectPanel
{
    private readonly Dictionary<string, TreeViewItem> _nodes = new(OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private bool _building;
    internal ProjectFileNode? Snapshot { get; private set; }
    internal ProjectFileNode? SelectedNode => (_projectTree.SelectedItem as TreeViewItem)?.Tag as ProjectFileNode;
    internal event Action? ResourceSelectionChanged;
    private Task RefreshResourcesAsync()
    {
        if (Context.Current is { } project) ShowProjectTree(project, true);
        return Task.CompletedTask;
    }

    private void ShowProjectTree(XyaProject project, bool register = false)
    {
        _building = true;
        try
        {
            var resources = Context.Resources!;
            var snapshot = register ? resources.RefreshCatalog() : ProjectCatalog.Read(project);
            RenderSnapshot(snapshot);
            _status.Text = resources.IdentityIssues.Count == 0 ? "" : $"资源身份异常：{resources.IdentityIssues.Count} 项（详见日志）";
            foreach (string issue in resources.IdentityIssues) _wb.Log.Write($"[XYA/身份] {issue}");
            LogReferenceReport(resources.ReferenceReport);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _projectTree.Items.Clear(); _nodes.Clear(); Snapshot = null;
            _status.Text = $"资源读取失败：{error.Message}";
            _wb.Log.Write($"[XYA/目录] {_status.Text}");
        }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private void ClearProjectTree()
    {
        _building = true;
        try { _projectTree.Items.Clear(); _nodes.Clear(); Snapshot = null; }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private void OnTreeSelection()
    {
        if (!_building) ResourceSelectionChanged?.Invoke();
    }

    internal void SelectResource(ProjectFileNode node, bool expandDirectory = true)
    {
        if (!_nodes.TryGetValue(node.Path, out var item)) return;
        _building = true;
        try
        {
            for (string? path = System.IO.Path.GetDirectoryName(node.Path); path is not null && _nodes.TryGetValue(path, out var parent);
                path = System.IO.Path.GetDirectoryName(path)) parent.IsExpanded = true;
            if (expandDirectory && node.IsDirectory) SetBranchExpansion(item, true);
            _projectTree.SelectedItems?.Clear(); _projectTree.SelectedItem = item;
        }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private TreeViewItem BuildNode(ProjectFileNode node, int depth, bool[] guides, bool last, HashSet<string> expanded, bool expandAll)
    {
        var item = new TreeViewItem { Header = node.IsDirectory ? EditorNativeTreeLayout.Caption(node.Name, depth == 0) : FileCaption(node.Name),
            Tag = node, IsExpanded = node.Children.Count > 0 && (expandAll || expanded.Contains(node.Path)) };
        _nodes.Add(node.Path, item);
        if (item.Header is Control header)
        {
            ToolTip.SetTip(header, node.Name); BindResourceHeader(header, node);
            if (header is Grid grid && grid.Children.OfType<TextBlock>().FirstOrDefault() is { } title) title.TextTrimming = TextTrimming.None;
        }
        bool[] next = depth == 0 ? [] : [..guides, !last];
        var children = node.Children.Where(child => _visiblePaths.Contains(child.Path)).ToArray();
        for (int i = 0; i < children.Length; i++)
            item.Items.Add(BuildNode(children[i], depth + 1, next, i == children.Length - 1, expanded, expandAll));
        if (children.Length == 0) item.IsExpanded = false;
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