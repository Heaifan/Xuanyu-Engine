using Avalonia.Controls;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private sealed record EntityTreeNode(string Key, string Label, string Icon, Action Select,
        IReadOnlyList<EntityTreeNode> Children, Func<ContextMenu>? Menu = null);

    private void AddEntityTree(EntityTreeNode root, string selected, bool expandAll = true)
    {
        var panel = new StackPanel(); _rows.Children.Add(panel);
        var folded = new HashSet<string>(StringComparer.Ordinal);
        if (!expandAll) FoldChildren(root);
        void FoldChildren(EntityTreeNode node)
        {
            foreach (var child in node.Children)
            {
                if (child.Children.Count > 0) folded.Add(child.Key);
                FoldChildren(child);
            }
        }
        void Paint()
        {
            panel.Children.Clear(); Render(root, 0, [], true);
        }
        void Render(EntityTreeNode node, int depth, bool[] guides, bool last)
        {
            var model = new LeftTreeNode(node.Label, node.Icon) { IsExpanded = !folded.Contains(node.Key) };
            if (node.Children.Count > 0) model.Children.Add(new LeftTreeNode("", "Nodes/file"));
            var row = new LeftTreeRow(model, depth, guides, last);
            row.Refresh(node.Key == selected);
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