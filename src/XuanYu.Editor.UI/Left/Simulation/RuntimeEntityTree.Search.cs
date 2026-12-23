using Avalonia.Controls;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class RuntimeEntityTree
{
    private readonly Dictionary<Guid, bool> _beforeSearch = [];
    private string _query = "";
    internal int VisibleCount => _rows.Values.Count(row => row.IsVisible);

    internal void Search(string query)
    {
        _query = query;
        var names = _shape.ToDictionary(n => n.Id, n => n.Name);
        foreach (var root in Items.OfType<TreeViewItem>()) Filter(root);

        bool Filter(TreeViewItem row)
        {
            var id = (Guid)row.Tag!;
            bool match = names[id].Contains(query, StringComparison.OrdinalIgnoreCase);
            foreach (var child in row.Items.OfType<TreeViewItem>()) match |= Filter(child);
            if (query.Length > 0)
            {
                _beforeSearch.TryAdd(id, row.IsExpanded);
                row.IsExpanded = match && row.Items.Count > 0;
            }
            else if (_beforeSearch.Remove(id, out bool expanded)) row.IsExpanded = expanded;
            row.IsVisible = match;
            return match;
        }
    }
}
