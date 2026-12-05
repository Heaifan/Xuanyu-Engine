using Avalonia.Controls;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftSceneTree
{
    internal MenuItem CreateUnifiedCreateItem() => CreateItem();

    internal ContextMenu CreateUnifiedEntityMenu(Guid id, Action renameAction, Action? deleteAction = null)
    {
        var menu = CreateSceneMenu();
        var rename = LeftMenuStyle.Item("重命名实例", "✎");
        rename.Click += (_, _) => renameAction();
        var delete = LeftMenuStyle.Item("删除实例", "×");
        delete.Click += (_, _) => { if (deleteAction is not null) deleteAction(); else _scene.Delete(id); };
        menu.Items.Add(LeftMenuStyle.Divider());
        menu.Items.Add(rename);
        AddEntityCopyItems(menu, id);
        menu.Items.Add(CreateOrganizationMenu(menu, id));
        menu.Items.Add(delete);
        AddEntityGroupDeleteItem(menu, id);
        return menu;
    }

    private void AddEntityCopyItems(ContextMenu menu, Guid id)
    {
        if (!_scene.CanCopyEntity(id)) return;
        var copy = LeftMenuStyle.Item("复制实体", "＋");
        copy.Click += (_, _) => _scene.CopyEntity(id);
        menu.Items.Add(copy);
        if (_scene.World.GetOrganizationChildren(id).Count == 0 || !_scene.CanCopyEntity(id, true)) return;
        var group = LeftMenuStyle.Item("复制整个编制", "＋");
        group.Click += (_, _) => _scene.CopyEntity(id, true);
        menu.Items.Add(group);
    }

    private void AddEntityGroupDeleteItem(ContextMenu menu, Guid id)
    {
        if (_scene.World.GetOrganizationChildren(id).Count == 0 || !_scene.CanCopyEntity(id, true)) return;
        var group = LeftMenuStyle.Item("删除整个编制", "×");
        group.Click += (_, _) => _scene.DeleteEntityGroup(id);
        menu.Items.Add(group);
    }
}