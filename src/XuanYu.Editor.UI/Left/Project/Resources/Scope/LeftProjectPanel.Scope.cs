using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private ProjectResourceScope _scope;
    private HashSet<string> _visiblePaths = [];
    internal event Action? RevealAllRequested;
    internal event Action? ClearSearchRequested;
    internal event Action<string>? ToolResourceOpenRequested;
    private string _resourceSearch = "";

    internal void SetResourceSearch(string query)
    {
        if (_resourceSearch == query) return;
        _resourceSearch = query;
        if (Snapshot is not { } snapshot) return;
        _building = true;
        try { RenderSnapshot(snapshot); }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private bool CanOpenToolResource(ProjectFileNode node) => !node.IsDirectory &&
        (!_wb.IsSimulating || node.Kind == ProjectResourceKind.XyrWorkflow) &&
        Context.Resources is { } resources && (node.Kind is ProjectResourceKind.XysAsset or ProjectResourceKind.XylObject or ProjectResourceKind.XylModel or ProjectResourceKind.XylCompositeModel or ProjectResourceKind.XylExperiment or ProjectResourceKind.XyrWorkflow ||
        resources.Graphics.Contains(node.Path) && node.Kind == ProjectResourceKind.Vector || node.Kind == ProjectResourceKind.Json && resources.IsEntityPackageFile(node.Path));

    internal void RefreshToolTree(string? target)
    {
        if (Context.Current is not { } project) return;
        ShowProjectTree(project);
        if(target is not null) RevealOperationResult(target);
    }

    private void RevealOperationResult(string path)
    {
        XylBrowserLocation?.Invoke(path);
        if (!_nodes.ContainsKey(path)) ClearSearchRequested?.Invoke();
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
        var expanded = SavedExpansion(snapshot, scopeChanged);
        bool expandAll = scopeChanged || Snapshot is null || !_nodes.Comparer.Equals(Snapshot.Path, snapshot.Path);
        string? selected = SelectedNode?.Path; Guid? entity = SelectedWorldEntity?.Id;
        _previousSceneNodes = _nodes.Where(p => p.Value.Tag is ProjectFileNode n && n.Kind == ProjectResourceKind.Scene && p.Value.Items.Count > 0).Select(p => p.Key).ToHashSet(_nodes.Comparer);
        _projectTree.Items.Clear(); _nodes.Clear(); _entityNodes.Clear(); Snapshot = snapshot;
        _visiblePaths = _worldTree ? ProjectResourceSearch.ScenePaths(snapshot, _resourceSearch)
            : ProjectResourceSearch.VisiblePaths(snapshot, _scope, _resourceSearch);
        IncludeWorldSearch();
        ApplyGraphicsFilter();
        expandAll |= _resourceSearch.Trim().Length > 0;
        if (_scope == ProjectResourceScope.All && expandAll && _resourceSearch.Trim().Length == 0)
        {
            expanded.Clear(); expanded.Add(snapshot.Path); expandAll = false;
        }
        if (_scope == ProjectResourceScope.Workflow && _resourceSearch.Trim().Length == 0)
        {
            if (expandAll)
                foreach (var node in snapshot.Descendants().Where(n => n.IsDirectory &&
                    (n.Path == Path.Combine(snapshot.Path, "Simulation") || n.Path == Path.Combine(snapshot.Path, "Simulation", "Mechanisms"))))
                    expanded.Add(node.Path);
            expanded.Add(snapshot.Path); expandAll = false;
        }
        var root = BuildNode(snapshot, 0, [], true, expanded, expandAll);
        _projectTree.Items.Add(root);
        CountVisibleResources();
        _projectTree.SelectedItem = _worldTree && !scopeChanged && entity is Guid id && _entityNodes.TryGetValue(id, out var entityItem)
            ? entityItem : !scopeChanged && selected is not null && _nodes.TryGetValue(selected, out var item)
            ? item : PreferredFolder(root);
    }

    private TreeViewItem PreferredFolder(TreeViewItem root)
    {
        string? name = _scope switch
        {
            ProjectResourceScope.World => "World", ProjectResourceScope.Terrain => "Terrain",
            ProjectResourceScope.Simulation or ProjectResourceScope.Workflow => "Simulation", ProjectResourceScope.Graphics => "Graphics",
            ProjectResourceScope.Entities => "Entities", _ => null
        };
        return name is null ? root : root.Items.OfType<TreeViewItem>().FirstOrDefault(item =>
            item.Tag is ProjectFileNode node && node.IsDirectory && node.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? root;
    }
}
