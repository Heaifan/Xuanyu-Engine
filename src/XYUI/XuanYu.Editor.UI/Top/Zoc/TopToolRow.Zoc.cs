using Avalonia.Controls;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    internal static MenuItem CreateZocMenu(Workbench wb)
    {
        var toggle = Item("显示控制域", wb.ToggleZoc);
        var first = Item("绑定 / 解除 A 槽（蓝）", () => wb.AssignSelectedZoc(false));
        var second = Item("绑定 / 解除 B 槽（红）", () => wb.AssignSelectedZoc(true));
        var clear = Item("清除显示槽", wb.ClearZocSlots);
        var menu = new MenuItem { Header = "控制域", ItemsSource = new[] { toggle, first, second, clear } };
        void Refresh()
        {
            menu.IsVisible = wb.ZocPage;
            toggle.Header = wb.Zoc.Enabled ? "隐藏控制域" : "显示控制域";
            first.IsEnabled = second.IsEnabled = !wb.IsSimulating && wb.Scene.SelectedId is not null;
            clear.IsEnabled = !wb.IsSimulating;
        }
        wb.Changed += Refresh; Refresh();
        return menu;
    }

    private static MenuItem Item(string label, Action action)
    {
        var item = new MenuItem { Header = label };
        item.Click += (_, _) => action();
        return item;
    }
}