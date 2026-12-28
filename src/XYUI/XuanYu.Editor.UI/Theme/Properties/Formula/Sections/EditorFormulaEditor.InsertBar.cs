using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildTools()
    {
        var tools = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Sm };
        var symbols = BuildOperatorGroups();
        var viewport = new ScrollViewer { Content = symbols, IsVisible = true, MinHeight = 0,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var viewportFrame = new Border
        {
            Child = viewport,
            Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius,
            Padding = new Thickness(EditorSpacing.Sm),
            MinHeight = 0
        };
        void AddTool(string label, Control pane)
        {
            var button = InsertButton(label, "点击展开或收起" + label, () =>
            {
                bool open = !viewport.IsVisible || viewport.Content != pane;
                viewport.Content = pane;
                viewport.Offset = default;
                viewport.IsVisible = open;
                foreach (var item in row.Children.OfType<Button>())
                {
                    bool active = open && Equals(item.Content, label);
                    item.Background = active ? EditorButtonPalette.Selected : EditorTheme.PanelBg;
                    item.Foreground = active ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
                    item.FontWeight = active ? Avalonia.Media.FontWeight.SemiBold : Avalonia.Media.FontWeight.Normal;
                }
            });
            if (label == "运算符")
            {
                button.Background = EditorButtonPalette.Selected;
                button.Foreground = EditorButtonPalette.SelectedForeground;
                button.FontWeight = Avalonia.Media.FontWeight.SemiBold;
            }
            row.Children.Add(button);
        }
        AddTool("运算符", symbols);
        AddTool($"变量 ({_variableNames.Count})", BuildVariables());
        AddTool("高级模式", BuildAdvancedPanel());
        tools.Children.Add(row);
        EditorPropertyChoices.Place(tools, viewportFrame, 0, 1);
        return tools;
    }
}
