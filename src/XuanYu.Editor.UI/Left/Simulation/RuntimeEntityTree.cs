using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.World;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class RuntimeEntityTree : TreeView
{
    protected override Type StyleKeyOverride => typeof(TreeView);
    private readonly record struct Node(Guid Id, string Name, Guid? Parent, bool Visible);
    private readonly Dictionary<Guid, TreeViewItem> _rows = [];
    private WorldScene? _world;
    private Node[] _shape = [];
    internal Guid? SelectedId => (SelectedItem as TreeViewItem)?.Tag is Guid id ? id : null;
    internal int EntityCount => _shape.Length;

    internal void Refresh(WorldScene? world, Guid? initialSelection)
    {
        var shape = world is null ? Array.Empty<Node>() : world.Entities.Select(e =>
            new Node(e.Id, e.Name, world.GetOrganizationParent(e.Id), e.IsVisible)).ToArray();
        bool sameWorld = ReferenceEquals(_world, world);
        if (sameWorld && _shape.SequenceEqual(shape)) return;
        if (!sameWorld) _beforeSearch.Clear();
        Guid? selected = sameWorld ? SelectedId : initialSelection;
        Dictionary<Guid, bool> expanded = sameWorld ? _rows.ToDictionary(p => p.Key, p => p.Value.IsExpanded) : [];
        _world = world;
        _shape = shape;
        Items.Clear();
        _rows.Clear();
        var groups = shape.ToLookup(n => n.Parent);
        var roots = groups[null].ToArray();
        for (int i = 0; i < roots.Length; i++)
            Items.Add(Build(roots[i], groups, expanded, 0, [], i == roots.Length - 1));
        if (_query.Length > 0) Search(_query);
        SelectedItem = selected is Guid id && _rows.TryGetValue(id, out var row) ? row : null;
    }

    internal void Reveal(Guid? id)
    {
        if (id is not Guid value || !_rows.TryGetValue(value, out var row))
        { SelectedItem = null; return; }
        for (Guid? parent = _world!.GetOrganizationParent(value); parent is Guid upper;
            parent = _world.GetOrganizationParent(upper))
            _rows[upper].IsExpanded = true;
        SelectedItem = row;
        row.BringIntoView();
    }

    private TreeViewItem Build(Node node, ILookup<Guid?, Node> groups, Dictionary<Guid, bool> expanded,
        int depth, bool[] guides, bool last)
    {
        var title = new TextBlock { Text = node.Name, FontSize = EditorControlStyles.FontSize,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var header = new Grid { ColumnDefinitions = new("21,*"), Children = { LeftSvgIcon.Create("Nodes/file") },
            Opacity = node.Visible ? 1 : .55 };
        Grid.SetColumn(title, 1); header.Children.Add(title);
        ToolTip.SetTip(header, node.Name + " · " + node.Id);
        var row = new TreeViewItem { Header = header, Tag = node.Id,
            IsExpanded = expanded.GetValueOrDefault(node.Id, true) };
        _rows.Add(node.Id, row);
        var children = groups[node.Id].ToArray();
        bool[] next = depth == 0 ? [] : [..guides, !last];
        for (int i = 0; i < children.Length; i++)
            row.Items.Add(Build(children[i], groups, expanded, depth + 1, next, i == children.Length - 1));
        EditorNativeTreeLayout.Apply(row, depth, guides, last);
        return row;
    }
}
