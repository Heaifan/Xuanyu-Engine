using Avalonia.Controls;
using Avalonia.Input;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftSceneTree
{
    internal ContextMenu CreateSceneMenu()
    {
        ContextMenu menu = LeftMenuStyle.Create();
        menu.Items.Add(CreateItem());
        return menu;
    }

    internal ContextMenu CreateBlankSceneMenu()
    {
        var menu = LeftMenuStyle.Create();
        AddCreateItems(menu);
        return menu;
    }

    private ContextMenu CreateNodeMenu(LeftTreeNode node, LeftTreeRow row)
    {
        ContextMenu menu = CreateSceneMenu();
        if (node.Item is not { } item)
            return menu;

        MenuItem rename = LeftMenuStyle.Item(
            "重命名", "✎", new KeyGesture(Key.F2));
        rename.Click += (_, _) => row.BeginRename(
            name => _scene.Rename(item.Id, name));
        MenuItem delete = LeftMenuStyle.Item(
            "删除实例", "×", new KeyGesture(Key.Delete));
        delete.Click += (_, _) => _scene.Delete(item.Id);
        menu.Items.Add(LeftMenuStyle.Divider());
        menu.Items.Add(rename);
        AddEntityCopyItems(menu, item.Id);
        menu.Items.Add(CreateOrganizationMenu(menu, item.Id));
        menu.Items.Add(delete);
        AddEntityGroupDeleteItem(menu, item.Id);
        return menu;
    }

    private MenuItem CreateItem()
    {
        MenuItem create = LeftMenuStyle.Item("创建", "＋",
            new KeyGesture(Key.A, KeyModifiers.Shift));
        AddCreateItems(create);
        return create;
    }

    private void AddCreateItems(ItemsControl target)
    {
        MenuItem cube = LeftMenuStyle.Item("立方体", "□");
        cube.Click += (_, _) => _createCube();
        target.Items.Add(cube);
        MenuItem logic = LeftMenuStyle.Item("无网格实体", "◇");
        logic.Click += (_, _) => _createLogic();
        target.Items.Add(logic);
        if (_createUnit is { } createUnit)
        {
            MenuItem unit = LeftMenuStyle.Item("单位", "▣");
            unit.Click += (_, _) => createUnit();
            target.Items.Add(unit);
        }
        if (_deployXys is { } deploy)
        {
            MenuItem entity = LeftMenuStyle.Item("XYS 实体", "◇");
            entity.Click += (_, _) => deploy();
            target.Items.Add(entity);
        }
    }
}