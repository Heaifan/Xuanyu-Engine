using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private bool _worldTree;
    private Guid? _shownSceneId;
    private HashSet<string> _previousSceneNodes = [];
    private LeftSceneTree _sceneCommands = null!;
    private readonly Dictionary<Guid, TreeViewItem> _entityNodes = [];
    private readonly HashSet<Guid> _collapsedEntities = [];
    private (Guid Id, string Name, Guid? Parent, bool Visible, bool Geo)[] _worldShape = [];
    internal PreviewObject? SelectedWorldEntity => (_projectTree.SelectedItem as TreeViewItem)?.Tag as PreviewObject;
    internal void BindWorldTree(LeftSceneTree commands)
    {
        _sceneCommands = commands;
        _wb.Scene.Changed += SyncWorldTree;
        _wb.ProjectSceneStateChanged += UpdateWorldSceneTitle;
        _wb.ProjectSceneChanged += () =>
        {
            bool changed = _shownSceneId != _wb.ActiveSceneId;
            _shownSceneId = _wb.ActiveSceneId;
            if (Context.Current is not { } project) return;
            ShowProjectTree(project);
            if (changed && _worldTree && _wb.ActiveScenePath is { } path && _nodes.TryGetValue(path, out var row) && row.Tag is ProjectFileNode node)
                SelectResource(node, false);
        };
    }

    internal void SetWorldTree(bool enabled)
    {
        if (_worldTree == enabled) return;
        _worldTree = enabled;
        if (Snapshot is not { } snapshot) return;
        RebuildWorldTree(snapshot);
    }

    private void SyncWorldTree()
    {
        if (!_worldTree || _building || Snapshot is not { } snapshot) return;
        var shape = _wb.Scene.Objects.Select(o => (o.Id, o.Name, _wb.World.GetOrganizationParent(o.Id), o.Visible, o.IsGeographic)).ToArray();
        if (!_worldShape.SequenceEqual(shape)) { _worldShape = shape; RebuildWorldTree(snapshot); }
        if (_wb.Scene.SelectedId is Guid id && _entityNodes.TryGetValue(id, out var row) && !row.IsSelected)
        {
            _building = true;
            try
            {
                if (_wb.ActiveScenePath is { } path && _nodes.TryGetValue(path, out var file))
                { ExpandResourceParents(path); file.IsExpanded = true; }
                for (Guid? parent = _wb.World.GetOrganizationParent(id); parent is Guid upper; parent = _wb.World.GetOrganizationParent(upper))
                    if (_entityNodes.TryGetValue(upper, out var ancestor)) ancestor.IsExpanded = true;
                _projectTree.SelectedItems?.Clear(); _projectTree.SelectedItem = row;
                row.BringIntoView();
            }
            finally { _building = false; }
            ResourceSelectionChanged?.Invoke();
        }
    }

    private void RebuildWorldTree(ProjectFileNode snapshot)
    {
        _building = true;
        try { RenderSnapshot(snapshot); }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }

    private bool IsActiveSceneNode(ProjectFileNode node) => _worldTree && node.Kind == ProjectResourceKind.Scene &&
        _wb.ActiveScenePath is { } path && _nodes.Comparer.Equals(path, node.Path);

    private Task OpenSceneResourceAsync(ProjectFileNode node)
    {
        _wb.OpenProjectScene(node.Path);
        if (_nodes.TryGetValue(node.Path, out var row)) row.IsExpanded = true;
        return Task.CompletedTask;
    }

    private void RememberEntityExpansion()
    {
        foreach (var (id, row) in _entityNodes)
            if (row.Items.Count > 0) { if (row.IsExpanded) _collapsedEntities.Remove(id); else _collapsedEntities.Add(id); }
    }

    private void IncludeWorldSearch()
    {
        string query = _resourceSearch.Trim();
        if (!_worldTree || query.Length == 0 || _wb.ActiveScenePath is not { } path ||
            !_wb.Scene.Objects.Any(o => o.Name.Contains(query, StringComparison.OrdinalIgnoreCase))) return;
        for (string? next = path; next is not null; next = Path.GetDirectoryName(next))
        { _visiblePaths.Add(next); if (_nodes.Comparer.Equals(next, Snapshot!.Path)) break; }
    }
}