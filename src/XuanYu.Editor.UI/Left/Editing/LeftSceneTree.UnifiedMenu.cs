using Avalonia.Controls;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftSceneTree
{
    internal MenuItem CreateUnifiedCreateItem() => CreateItem();

    internal ContextMenu CreateUnifiedEntityMenu(Guid id, Action renameAction)
    {
        var menu = CreateSceneMenu();
        var rename = LeftMenuStyle.Item("重命名", "✎");
        rename.Click += (_, _) => renameAction();
        var delete = LeftMenuStyle.Item("删除", "×");
        delete.Click += (_, _) => _scene.Delete(id);
        menu.Items.Add(LeftMenuStyle.Divider());
        menu.Items.Add(rename);
        menu.Items.Add(CreateOrganizationMenu(menu, id));
        menu.Items.Add(delete);
        return menu;
    }
}