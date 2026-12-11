using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal static class XyrWorkflowChoice
{
    internal static Control Build(TextBox field, Func<IReadOnlyList<string>> choices,
        Action selected, string? create = null)
    {
        var row = new Grid { ColumnDefinitions = new("*,24") };
        var button = new Button { Content = LeftSvgIcon.Create("Controls/chevron-down", 12) };
        EditorToolStyles.ApplyButton(button);
        button.Width = 24; button.MinWidth = 0; button.Height = button.MinHeight = field.Height;
        button.Padding = new Thickness(0); button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        field.CornerRadius = new CornerRadius(3, 0, 0, 3);
        button.CornerRadius = new CornerRadius(0, 3, 3, 0);
        button.BorderThickness = new Thickness(0, 1, 1, 1);
        ToolTip.SetTip(button, create is null ? "选择可引用变量" : "选择已有名称或新建");
        button.Click += (_, e) =>
        {
            e.Handled = true;
            var menu = new ContextMenu();
            foreach (string name in choices())
            {
                var item = new MenuItem { Header = name };
                item.Click += (_, _) => { field.Text = name; selected(); };
                menu.Items.Add(item);
            }
            if (create is not null)
            {
                var item = new MenuItem { Header = create };
                item.Click += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                { field.Focus(); field.SelectAll(); });
                menu.Items.Add(item);
            }
            else if (menu.Items.Count == 0) menu.Items.Add(new MenuItem { Header = "当前位置暂无已定义变量" });
            menu.Open(button);
        };
        row.Children.Add(field); Grid.SetColumn(button, 1); row.Children.Add(button);
        return row;
    }
}