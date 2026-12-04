using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private ProjectResourceScope _scope;
    private HashSet<string> _visiblePaths = [];
    internal event Action? RevealAllRequested;

    private void RevealOperationResult(string path)
    {
        if (!_nodes.ContainsKey(path)) RevealAllRequested?.Invoke();
        if (_nodes.TryGetValue(path, out var item) && item.Tag is ProjectFileNode node) SelectResource(node);
    }

    internal void SetScope(ProjectResourceScope scope)
    {
        if (_scope == scope) return;
        _scope = scope;
        if (Snapshot is not { } snapshot) return;
        _building = true;
        try { RenderSnapshot(snapshot, true); }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private void RenderSnapshot(ProjectFileNode snapshot, bool scopeChanged = false)
    {
        var expanded = _nodes.Where(p => p.Value.IsExpanded).Select(p => p.Key).ToHashSet(_nodes.Comparer);
        bool expandAll = scopeChanged || Snapshot is null || !_nodes.Comparer.Equals(Snapshot.Path, snapshot.Path);
        string? selected = SelectedNode?.Path;
        _projectTree.Items.Clear(); _nodes.Clear(); Snapshot = snapshot;
        _visiblePaths = ProjectWorkspaceScope.VisiblePaths(snapshot, _scope);
        var root = BuildNode(snapshot, 0, [], true, expanded, expandAll);
        _projectTree.Items.Add(root);
        _projectTree.SelectedItem = !scopeChanged && selected is not null && _nodes.TryGetValue(selected, out var item)
            ? item : PreferredFolder(root);
    }

    private TreeViewItem PreferredFolder(TreeViewItem root)
    {
        string? name = _scope switch
        {
            ProjectResourceScope.World => "World", ProjectResourceScope.Terrain => "Terrain",
            ProjectResourceScope.Simulation => "Simulation", ProjectResourceScope.Graphics => "Graphics",
            ProjectResourceScope.Entities => "Entities", _ => null
        };
        return name is null ? root : root.Items.OfType<TreeViewItem>().FirstOrDefault(item =>
            item.Tag is ProjectFileNode node && node.IsDirectory && node.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? root;
    }
}