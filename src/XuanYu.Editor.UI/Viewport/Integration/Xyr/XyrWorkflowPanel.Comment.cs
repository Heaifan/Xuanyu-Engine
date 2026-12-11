using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildComment(XyrWorkflowStep step, int line, Border row) =>
        BuildInlineField(step, line, row, step.Comment ?? "");

    private Control BuildInlineField(XyrWorkflowStep step, int line, Border row, string value)
    {
        var label = Text(value); label.TextTrimming = TextTrimming.CharacterEllipsis;
        label.Foreground = EditorTheme.TextSub; label.FontSize = 12;
        var host = new Border { Background = Brushes.Transparent, Child = label };
        ToolTip.SetTip(host, value.Length == 0 ? "双击添加注释" : value + "；双击编辑");
        host.Tapped += (_, e) =>
        {
            if (host.Child != label) { e.Handled = true; return; }
            Select(step.Id, line, row); e.Handled = true;
        };
        host.DoubleTapped += (_, e) =>
        {
            e.Handled = true;
            if (host.Child != label) return;
            Select(step.Id, line, row);
            var input = new TextBox { Text = value, Height = 24, MinHeight = 0, Padding = new Thickness(4, 0),
                FontSize = 12, PlaceholderText = "注释（可选）" };
            host.Child = input;
            ToolTip.SetTip(input, "Enter 保存；Esc 或离开取消");
            input.LostFocus += (_, _) => { if (host.Child == input) host.Child = label; };
            input.KeyDown += (_, key) =>
            {
                if (key.Key == Key.Enter)
                {
                    key.Handled = true;
                    Run(() => { _draft.SetComment(step.Id, input.Text); RefreshEditor(); _rows.Focus();
                        Notice("已更新注释。"); });
                }
                else if (key.Key == Key.Escape) { key.Handled = true; host.Child = label; _rows.Focus(); }
            };
            input.Focus(); input.SelectAll();
        };
        return host;
    }
}