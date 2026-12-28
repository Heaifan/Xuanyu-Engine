using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildVariables()
    {
        var panel = new Grid { RowDefinitions = new("Auto,Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        var search = new TextBox { PlaceholderText = "搜索变量名称" };
        var rows = new StackPanel { Spacing = EditorSpacing.Xs };
        var headings = new Grid { ColumnDefinitions = new("*,64,Auto"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "变量名", Foreground = EditorTheme.TextSub }, 0);
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "类型", Foreground = EditorTheme.TextSub }, 1);
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "当前值", Foreground = EditorTheme.TextSub }, 2);
        void Refresh()
        {
            rows.Children.Clear();
            foreach (string name in _variableNames.Where(n => n.Contains(search.Text?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)))
            {
                bool available = _variables.TryGetValue(name, out var value);
                string type = available ? (value.IsBoolean ? "布尔" : "数值") : "待运行";
                string current = !available ? "待计算" : value.IsBoolean
                    ? (value.AsBoolean() ? "true" : "false")
                    : value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                var columns = new Grid { ColumnDefinitions = new("*,64,Auto"), ColumnSpacing = EditorSpacing.Sm };
                EditorPropertyChoices.Place(columns, new TextBlock { Text = name, Foreground = EditorTheme.TextMain,
                    VerticalAlignment = VerticalAlignment.Center }, 0);
                EditorPropertyChoices.Place(columns, new TextBlock { Text = type, Foreground = EditorTheme.TextSub,
                    VerticalAlignment = VerticalAlignment.Center }, 1);
                EditorPropertyChoices.Place(columns, new TextBlock { Text = current, Foreground = EditorTheme.TextSub,
                    VerticalAlignment = VerticalAlignment.Center }, 2);
                var button = InsertButton("", "插入变量 " + name, () => Insert(name));
                button.Content = columns;
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                button.Background = EditorTheme.PanelBg;
                button.BorderBrush = EditorTheme.Border;
                button.CornerRadius = EditorControlStyles.RadiusCompact;
                button.Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs);
                rows.Children.Add(button);
            }
            if (rows.Children.Count == 0)
                rows.Children.Add(new TextBlock { Text = "没有匹配的变量", Foreground = EditorTheme.TextSub });
        }
        search.TextChanged += (_, _) => Refresh();
        panel.Children.Add(search);
        EditorPropertyChoices.Place(panel, headings, 0, 1);
        EditorPropertyChoices.Place(panel, new ScrollViewer { Content = rows, MinHeight = 0 }, 0, 2);
        Refresh();
        return panel;
    }
}
