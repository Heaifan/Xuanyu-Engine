using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private sealed record EntityTreeNode(string Key, string Label, string Icon, Action Select,
        IReadOnlyList<EntityTreeNode> Children, Func<ContextMenu>? Menu = null, Guid? Asset = null,
        string Value = "", string Origin = "");
    private readonly Dictionary<string, HashSet<string>> _treeFolds = new(StringComparer.Ordinal);
    private void AddEntityTree(EntityTreeNode root, string selected, bool expandAll = true) =>
        AddTree(_rows, [root], selected, $"main/{_resource}/{_mode}", expandAll);
    private void AddTree(StackPanel host, IReadOnlyList<EntityTreeNode> roots, string selected, string scope, bool expandAll = true, bool definitionColumns = false, bool assemblyColumns = false)
    {
        var panel = new StackPanel(); host.Children.Add(panel);
        if (!_treeFolds.TryGetValue(scope, out var folded))
        {
            _treeFolds[scope] = folded = new HashSet<string>(StringComparer.Ordinal);
            if (!expandAll) foreach (var root in roots) FoldChildren(root);
        }
        void FoldChildren(EntityTreeNode node)
        {
            foreach (var child in node.Children)
            { if (child.Children.Count > 0) folded.Add(child.Key); FoldChildren(child); }
        }
        void Paint()
        {
            panel.Children.Clear();
            for (int i = 0; i < roots.Count; i++) Render(roots[i], 0, [], i == roots.Count - 1);
        }
        void Render(EntityTreeNode node, int depth, bool[] guides, bool last)
        {
            var model = new LeftTreeNode(node.Label, node.Icon) { IsExpanded = !folded.Contains(node.Key) };
            if (node.Children.Count > 0) model.Children.Add(new LeftTreeNode("", "Nodes/file"));
            var row = new LeftTreeRow(model, depth, guides, last, AssetThumbnail(node.Asset, 16)); row.Tag = node.Key; row.Refresh(node.Key == selected);
            if (definitionColumns || assemblyColumns)
            {
                var name = (Control)row.Content!; row.Content = null;
                row.Content = assemblyColumns ? AssemblyColumns(name, node.Value, node.Origin) : EntityColumns(name, node.Value, node.Origin);
                row.HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
                row.BorderThickness = new Thickness(1); row.Margin = new Thickness(EditorSpacing.Xs, 0);
                row.Padding = new Thickness(EditorSpacing.Xs, 0);
            }
            if (ReferenceEquals(host, _resources))
            { row.BorderThickness = new Thickness(1); row.Margin = new Thickness(EditorSpacing.Xs,0,EditorSpacing.Xs,0); }
            if (node.Menu is not null) row.ContextMenu = node.Menu();
            row.ExpandRequested += () => { if (!folded.Add(node.Key)) folded.Remove(node.Key); Paint(); };
            row.Click += (_, _) => { selected = node.Key; node.Select(); Paint(); };
            panel.Children.Add(row);
            if (!model.IsExpanded) return;
            for (int i = 0; i < node.Children.Count; i++)
                Render(node.Children[i], depth + 1, depth == 0 ? [] : [.. guides, !last], i == node.Children.Count - 1);
        }
        Paint();
    }
}