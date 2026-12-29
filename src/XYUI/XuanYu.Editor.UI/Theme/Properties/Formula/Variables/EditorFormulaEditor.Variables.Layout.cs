using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildVariables()
    {
        var categories = new ComboBox { ItemsSource = VariableCategories(), SelectedIndex = 0, MinWidth = 110 };
        var search = new TextBox { PlaceholderText = "搜索变量名称" };
        var rows = new StackPanel { Spacing = EditorSpacing.Sm };
        var count = new TextBlock { Foreground = EditorTheme.TextSub, FontSize = EditorFontStyles.Caption };
        var selection = new VariableSelection();

        var headings = new Grid { ColumnDefinitions = new("*,56,72"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(headings, new TextBlock
        {
            Text = "变量名",
            Foreground = EditorTheme.TextSub,
            VerticalAlignment = VerticalAlignment.Center
        }, 0);
        EditorPropertyChoices.Place(headings, new TextBlock
        {
            Text = "类型",
            Foreground = EditorTheme.TextSub,
            VerticalAlignment = VerticalAlignment.Center
        }, 1);
        EditorPropertyChoices.Place(headings, new TextBlock
        {
            Text = "当前值",
            Foreground = EditorTheme.TextSub,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        }, 2);

        void Refresh() => RefreshVariables(rows, search.Text, categories.SelectedItem?.ToString() ?? "全部", count, selection);
        categories.SelectionChanged += (_, _) => Refresh();
        var filters = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = EditorSpacing.Sm };
        count.HorizontalAlignment = HorizontalAlignment.Right;
        count.VerticalAlignment = VerticalAlignment.Center;
        EditorPropertyChoices.Place(filters, categories, 0);
        EditorPropertyChoices.Place(filters, count, 1);
        search.TextChanged += (_, _) => Refresh();
        var panel = new Grid { RowDefinitions = new("Auto,Auto,Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        EditorPropertyChoices.Place(panel, search, 0);
        EditorPropertyChoices.Place(panel, filters, 0, 1);
        EditorPropertyChoices.Place(panel, new Border { Padding = new Thickness(EditorSpacing.Sm, 0), Child = headings }, 0, 2);
        EditorPropertyChoices.Place(panel, new ScrollViewer
        {
            Content = rows,
            MinHeight = 0,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        }, 0, 3);
        Refresh();
        return panel;
    }
}
