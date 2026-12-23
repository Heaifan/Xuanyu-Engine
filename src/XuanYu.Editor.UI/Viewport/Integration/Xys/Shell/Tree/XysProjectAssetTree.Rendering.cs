using Avalonia.Controls;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class ResourceBrowserTree
{
    internal void Replace(IEnumerable<Node> roots, string query)
    {
        string? path = Flatten(_roots).FirstOrDefault(n => n.Key == _selection)?.Path;
        if (_query.Length == 0) Remember(_roots);
        _query = query; _roots = roots.ToList();
        foreach (var root in _roots) ApplyState(root, query.Length > 0);
        if (path is not null && !Flatten(_roots).Any(n => n.Key == _selection))
            SelectFile(path, false);
        else Render();
    }

    private void Remember(IEnumerable<Node> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.Children.Count > 0) _folds[node.Key] = node.Expanded;
            Remember(node.Children);
        }
    }

    private void ApplyState(Node node, bool searching)
    {
        if (node.Children.Count > 0)
            node.Expanded = searching || _folds.GetValueOrDefault(node.Key, node.Expanded);
        foreach (var child in node.Children) ApplyState(child, searching);
    }

    private void Render()
    {
        Children.Clear(); _selectedRow = null; _selectedTarget = null;
        for (int i = 0; i < _roots.Count; i++) AddNode(_roots[i], 0, [], i == _roots.Count - 1);
    }

    private void AddNode(Node node, int depth, bool[] guides, bool last)
    {
        var row = new ResourceBrowserTreeRow(node, depth, guides, last, node.Key == _selection);
        if (node.Key == _selection) { _selectedRow = row; _selectedTarget = node.Target; }
        row.Selected += () =>
        {
            _selectedRow?.SetSelected(false); _selection = node.Key;
            _selectedRow = row; _selectedTarget = node.Target; Focus();
            _selectedRow?.SetSelected(true);
        };
        row.ExpandToggled += () => { node.Expanded = !node.Expanded; _folds[node.Key] = node.Expanded; Render(); };
        row.RowDoubleTapped += () =>
        {
            if (node.Path is not null) _open(node.Path);
            else ExpandAll(node);
            Render();
        };
        if (node.Target is { } target && ResourceMenuFactory is not null)
        { row.ContextMenu = ResourceMenuFactory(target); BindResourceRow?.Invoke(row, target); }
        Children.Add(row);
        if (!node.Expanded) return;
        for (int i = 0; i < node.Children.Count; i++)
            AddNode(node.Children[i], depth + 1, [..guides, !last], i == node.Children.Count - 1);
    }

    private static void ExpandAll(Node node)
    {
        if (node.Children.Count > 0) node.Expanded = true;
        foreach (var child in node.Children) ExpandAll(child);
    }

    internal void SelectFile(string path, bool reveal)
    {
        var nodes = Flatten(_roots).ToArray();
        var target = nodes.FirstOrDefault(n => n.Key == _selection && n.Path == path) ??
            nodes.FirstOrDefault(n => n.Key == path) ?? nodes.FirstOrDefault(n => n.Path == path);
        _selection = target?.Key;
        if (reveal && target is not null) foreach (var root in _roots) Reveal(root, target.Key);
        Render();
        if (reveal && target is not null) Dispatcher.UIThread.Post(() => Children.OfType<ResourceBrowserTreeRow>()
            .FirstOrDefault(row => row.Tag as string == target.Key)?.BringIntoView(), DispatcherPriority.Loaded);
    }

    private static IEnumerable<Node> Flatten(IEnumerable<Node> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in Flatten(node.Children)) yield return child;
        }
    }

    private static bool Reveal(Node node, string key)
    {
        if (node.Key == key) return true;
        foreach (var child in node.Children)
            if (Reveal(child, key)) { node.Expanded = true; return true; }
        return false;
    }
}