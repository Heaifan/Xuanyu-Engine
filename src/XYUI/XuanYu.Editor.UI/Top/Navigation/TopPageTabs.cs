using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Shortcuts;

namespace XuanYu.Editor.UI;

internal sealed class TopPageTabs : StackPanel
{
    private readonly Workbench _wb;
    private readonly Dictionary<PageId, Button> _buttons = [];
    private readonly ShortcutPreferences _shortcuts = ShortcutPreferences.Shared;
    private static readonly string[] CommandIds = ["workspace.project", "workspace.world",
        "workspace.terrain", "workspace.simulation", "workspace.tools"];

    public TopPageTabs(Workbench wb)
    {
        _wb = wb;
        Orientation = Orientation.Horizontal;
        Spacing = 4;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        foreach (PageInfo page in PageCatalog.All)
        {
            string label = page.Id switch
            {
                PageId.Project => "项目",
                PageId.World => "世界",
                PageId.Terrain => "地形",
                PageId.Simulation => "模拟",
                _ => "工具"
            };
            var button = new Button { Content = label };
            EditorControlStyles.ApplyButton(button);
            button.Height = button.MinHeight = 36;
            button.Padding = new Thickness(8, 0);
            ToolTip.SetTip(button, label);
            PageId id = page.Id;
            button.Click += (_, _) => _wb.SwitchTo(id);
            _buttons[id] = button;
            Children.Add(button);
        }
        _shortcuts.Changed += RefreshTips;
        RefreshTips();
    }

    private void RefreshTips()
    {
        for (int i = 0; i < PageCatalog.All.Count; i++)
        {
            var page = PageCatalog.All[i];
            ToolTip.SetTip(_buttons[page.Id], $"{page.Title}  {_shortcuts.Get(CommandIds[i])?.ToString() ?? "未绑定"}");
        }
    }

    internal void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e)) return;
        int index = Array.FindIndex(CommandIds, id => _shortcuts.Matches(id, e));
        if (index < 0) return;
        e.Handled = true;
        _wb.SwitchTo(PageCatalog.All[index].Id);
    }

    public void Refresh()
    {
        foreach ((PageId id, Button button) in _buttons)
        {
            bool active = id == _wb.CurrentId;
            TopToolRow.Paint(button, active);
            button.FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
        }
    }
}