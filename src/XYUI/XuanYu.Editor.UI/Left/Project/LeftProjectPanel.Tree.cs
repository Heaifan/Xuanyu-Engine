using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Preview;
namespace XuanYu.Editor.UI.Left;
internal sealed partial class LeftProjectPanel
{
    private readonly Dictionary<string, TreeViewItem> _nodes = new(OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private bool _building, _folderExpansionAttached;
    internal ProjectFileNode? Snapshot { get; private set; }
    internal ProjectFileNode? SelectedNode => (_projectTree.SelectedItem as TreeViewItem)?.Tag as ProjectFileNode;
    internal event Action? ResourceSelectionChanged;
    internal event Action? ResourceFilesChanged;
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
            if (!_folderExpansionAttached)
            {
                _projectTree.DoubleTapped += (_, _) =>
                {
                    if (_projectTree.SelectedItem is not TreeViewItem
                        { Tag: ProjectFileNode { IsDirectory: true } } folder) return;
                    _building = true;
                    try { SetBranchExpansion(folder, true); }
                    finally { _building = false; }
                };
                _folderExpansionAttached = true;
            }
            _status.Text = resources.IdentityIssues.Count == 0 ? "" : $"资源身份异常：{resources.IdentityIssues.Count} 项（详见日志）";
            foreach (string issue in resources.IdentityIssues) _wb.Log.Write($"[XYA/身份] {issue}");
            LogReferenceReport(resources.ReferenceReport);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _projectTree.Items.Clear(); _nodes.Clear(); _entityNodes.Clear(); Snapshot = null; CountVisibleResources();
            _status.Text = $"资源读取失败：{error.Message}";
            _wb.Log.Write($"[XYA/目录] {_status.Text}");
        }
        finally { _building = false; }
        if (register && Snapshot is not null) ResourceFilesChanged?.Invoke();
        ResourceSelectionChanged?.Invoke();
    }

    private void ClearProjectTree()
    {
        _building = true;
        try { _projectTree.Items.Clear(); _nodes.Clear(); _entityNodes.Clear(); Snapshot = null; CountVisibleResources(); }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private void OnTreeSelection()
    {
        if (_building) return;
        if (_worldTree)
        {
            _building = true;
            try { _wb.Scene.Select(SelectedWorldEntity?.Id); }
            finally { _building = false; }
        }
        ResourceSelectionChanged?.Invoke();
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
            if (!ReferenceEquals(_projectTree.SelectedItem, item) || _projectTree.SelectedItems?.Count != 1)
            { _projectTree.SelectedItems?.Clear(); _projectTree.SelectedItem = item; }
            if (_worldTree) _wb.Scene.Select(null);
        }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }
}
