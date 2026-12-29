using Avalonia.Controls;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ResourceBrowserTree : StackPanel
{
    internal sealed class Node(string key, string label, string? path, ProjectFileNode? file, string tip, List<Node> children)
    {
        internal string Key { get; } = key;
        internal string Label { get; } = label;
        internal string? Path { get; } = path;
        internal ProjectFileNode? File { get; } = file;
        internal ProjectFileNode? Target { get; init; } = file;
        internal FolderSystem? Binding { get; init; }
        internal string Tip { get; } = tip;
        internal List<Node> Children { get; } = children;
        internal bool Expanded { get; set; }
    }

    private readonly Action<string> _open;
    private readonly Dictionary<string, bool> _folds = new(StringComparer.Ordinal);
    private List<Node> _roots = [];
    private string _query = "";
    private string? _selection;
    private ResourceBrowserTreeRow? _selectedRow;
    private ProjectFileNode? _selectedTarget;
    internal Func<ProjectFileNode, ContextMenu>? ResourceMenuFactory { get; set; }
    internal Action<Control, ProjectFileNode>? BindResourceRow { get; set; }
    internal ProjectFileNode? SelectedTarget => _selectedTarget;

    internal ResourceBrowserTree(Action<string> open)
    { _open = open; Focusable = true; }

    internal bool HasSelection => _selection is not null;

    internal Node FolderNode(string key, string label, bool expanded = true) =>
        new(key, label, null, null, "", []) { Expanded = expanded };

    internal Node FileNode(ProjectFileNode node, string label, string tip) =>
        new(node.Path, label, node.Path, node, tip, []);

    internal Node? ProjectNode(ProjectFileNode node, IReadOnlyDictionary<string, Node> visible,
        FolderSystem system, string query, Func<ProjectFileNode, int> order, FolderSystem? inherited = null)
    {
        if (!node.IsDirectory) return visible.GetValueOrDefault(node.Path);
        var binding = node.ExplicitFolderBinding ?? inherited;
        var children = node.Children.OrderBy(order).Select(child => ProjectNode(child, visible, system, query, order, binding))
            .Where(child => child is not null).Cast<Node>().ToList();
        if (children.Count == 0 && (binding != system || !node.Name.Contains(query, StringComparison.OrdinalIgnoreCase))) return null;
        var folder = new Node(node.Path, node.Name, null, null, node.Path, []) { Target = node, Binding = binding, Expanded = true };
        folder.Children.AddRange(children);
        return folder;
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
}
