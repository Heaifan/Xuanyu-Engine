using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private void AttachRowMenu(Grid row, Border border, XyrWorkflowStep step, bool hasBranches, int line)
    {
        var menu = new ContextMenu();
        void Item(string title, Action action)
        {
            var item = new MenuItem { Header = title };
            item.Click += (_, _) => Run(() => { Select(step.Id, line, border); action(); });
            menu.Items.Add(item);
        }
        void Toggle()
        {
            if (!_collapsed.Add(step.Id)) _collapsed.Remove(step.Id);
            _selected = step.Id; _insertion = null; RefreshEditor();
        }
        if (hasBranches) Item(_collapsed.Contains(step.Id) ? "展开分支" : "折叠分支", Toggle);
        Item(_active.Breakpoints.Contains(step.Id) ? "取消断点（F9）" : "设置断点（F9）", () => ToggleBreakpoint(step.Id));
        Item("编辑参数", () => FocusInspectorField(false));
        Item("编辑注释", () => FocusInspectorField(true));
        Item("复制指令", CopySelected); Item("在下方粘贴", Paste); Item("删除指令", DeleteSelected);
        border.ContextMenu = menu;
        Button Small(Control glyph, string tip, Action action, int column)
        {
            var button = new Button { Content = glyph }; TopToolRow.StyleButton(button);
            button.Padding = new Thickness(0); button.MinWidth = 0;
            button.Height = button.MinHeight = 22; button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.Background = Avalonia.Media.Brushes.Transparent; button.BorderBrush = Avalonia.Media.Brushes.Transparent;
            button.Resources["ButtonBorderBrushPointerOver"] = EditorTheme.Border;
            ToolTip.SetTip(button, tip); button.Click += (_, _) => Run(action); Place(row, button, column); return button;
        }
        if (hasBranches) Small(WorkflowGlyph(_collapsed.Contains(step.Id) ? "M6 3L11 8L6 13" : "M3 6L8 11L13 6", 16), "展开或折叠分支", Toggle, 7);
        Small(WorkflowDots(false), "指令操作", () => { Select(step.Id, line, border); menu.Open(border); }, 8);
    }
}