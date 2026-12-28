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
        var categoryButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        var search = new TextBox { PlaceholderText = "搜索变量名称" };
        var rows = new StackPanel { Spacing = EditorSpacing.Xs };
        var count = new TextBlock { Foreground = EditorTheme.TextSub, FontSize = EditorFontStyles.Caption };
        var selectedCategory = "全部";
        var selection = new VariableSelection();


        var headings = new Grid { ColumnDefinitions = new("*,64,Auto"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "变量名", Foreground = EditorTheme.TextSub }, 0);
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "类型", Foreground = EditorTheme.TextSub }, 1);
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "当前值", Foreground = EditorTheme.TextSub }, 2);

        void Refresh() => RefreshVariables(rows, search.Text, selectedCategory, count, selection, PaintCategories);
        void PaintCategories() => PaintVariableCategories(categoryButtons, selectedCategory);

        foreach (string category in VariableCategories())
        {
            var button = EditorPropertyChoices.Button(category, "筛选 " + category + " 变量", () =>
            {
                selectedCategory = category;
                PaintCategories();
                Refresh();
            });
            button.Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro);
            categoryButtons.Children.Add(button);
        }

        search.TextChanged += (_, _) => Refresh();
        var panel = new Grid { RowDefinitions = new("Auto,Auto,Auto,Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        EditorPropertyChoices.Place(panel, search, 0);
        EditorPropertyChoices.Place(panel, categoryButtons, 0, 1);
        EditorPropertyChoices.Place(panel, count, 0, 2);
        EditorPropertyChoices.Place(panel, headings, 0, 3);
        EditorPropertyChoices.Place(panel, new ScrollViewer
        {
            Content = rows,
            MinHeight = 0,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        }, 0, 4);
        Refresh();
        return panel;
    }
}
