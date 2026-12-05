using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private void AddWorldEntities(TreeViewItem scene, int depth, bool[] guides)
    {
        var objects = _wb.Scene.Objects.ToArray();
        var groups = objects.Where(o => _wb.World.GetOrganizationParent(o.Id) is not null)
            .GroupBy(o => _wb.World.GetOrganizationParent(o.Id)!.Value).ToDictionary(g => g.Key, g => g.ToArray());
        var roots = objects.Where(o => _wb.World.GetOrganizationParent(o.Id) is null).ToArray();
        string query = _resourceSearch.Trim();
        bool all = query.Length == 0 || ((XuanYu.Editor.Xya.ProjectFileNode)scene.Tag!).Name.Contains(query, StringComparison.OrdinalIgnoreCase);
        bool Matches(PreviewObject o) => all || o.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            (groups.TryGetValue(o.Id, out var children) && children.Any(Matches));
        var visible = roots.Where(Matches).ToArray();
        _collapsedEntities.RemoveWhere(id => objects.All(o => o.Id != id));
        for (int i = 0; i < visible.Length; i++)
            scene.Items.Add(BuildWorldEntity(visible[i], depth, guides, i == visible.Length - 1, groups, Matches));
    }

    private TreeViewItem BuildWorldEntity(PreviewObject obj, int depth, bool[] guides, bool last,
        Dictionary<Guid, PreviewObject[]> groups, Func<PreviewObject, bool> matches)
    {
        var header = FileCaption(obj.Name);
        var grid = (Grid)header;
        grid.Children.RemoveAt(0);
        grid.Children.Insert(0, LeftSvgIcon.Create(obj.Mesh is null ? "Nodes/file" : "Nodes/mesh"));
        header.Opacity = obj.Visible ? 1 : .55;
        var row = new TreeViewItem { Header = header, Tag = obj, IsExpanded = !_collapsedEntities.Contains(obj.Id) || _resourceSearch.Trim().Length > 0 };
        _entityNodes.Add(obj.Id, row);
        row.ContextMenu = _sceneCommands.CreateUnifiedEntityMenu(obj.Id, () => RenameWorldEntity(obj), () => DeleteWorldInstance(obj));
        header.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(header).Properties.IsRightButtonPressed)
            { _projectTree.SelectedItems?.Clear(); _projectTree.SelectedItem = row; }
        };
        header.DoubleTapped += (_, e) =>
        {
            e.Handled = true; _wb.Scene.Select(obj.Id);
            if (obj.IsGeographic) _wb.FocusG07Entity();
            else { var p = _wb.World.Find(obj.Id)!.Transform.Spatial; _wb.Scene.Camera?.Focus(p.X, p.Y, p.Z); }
        };
        if (groups.TryGetValue(obj.Id, out var children))
        {
            var visible = children.Where(matches).ToArray();
            bool[] next = [..guides, !last];
            for (int i = 0; i < visible.Length; i++) row.Items.Add(BuildWorldEntity(visible[i], depth + 1, next, i == visible.Length - 1, groups, matches));
        }
        EditorNativeTreeLayout.Apply(row, depth, guides, last);
        return row;
    }

    private void RenameWorldEntity(PreviewObject obj)
    {
        var name = new TextBox { Text = obj.Name };
        ShowPrompt("重命名实体", "仅修改当前场景实例名称。", name, "确定", () => _wb.Scene.Rename(obj.Id, name.Text ?? ""));
    }

    private void DeleteWorldInstance(PreviewObject obj)
    {
        string name = obj.Name;
        if (_wb.Scene.Delete(obj.Id)) _wb.Log.Write($"[世界/删除实例] {name} · {obj.Id}");
    }

    private bool HandleWorldEntityKey(KeyEventArgs e)
    {
        if (!_worldTree || SelectedWorldEntity is not { } obj) return false;
        if (e.Key == Key.F2 && e.KeyModifiers == KeyModifiers.None) { e.Handled = true; RenameWorldEntity(obj); }
        else if (e.Key == Key.D && e.KeyModifiers == KeyModifiers.Shift) { e.Handled = true; _wb.Scene.CopyEntity(obj.Id); }
        else if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None) { e.Handled = true; DeleteWorldInstance(obj); }
        else if (e.Key == Key.A && e.KeyModifiers == KeyModifiers.Shift && _entityNodes.TryGetValue(obj.Id, out var row))
        { e.Handled = true; row.ContextMenu?.Open(row); }
        else return false;
        return true;
    }
}