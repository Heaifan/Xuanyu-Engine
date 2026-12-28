using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly StackPanel _categoryButtons = new() { Spacing = EditorSpacing.Xs };
    private readonly StackPanel _libraryRows = new() { Spacing = EditorSpacing.Xs };
    private readonly TextBox _librarySearch = new() { PlaceholderText = "搜索函数名称或说明" };
    private readonly TextBlock _libraryCount = new() { Foreground = EditorTheme.TextSub };
    private string _selectedCategory = "全部";

    private Control BuildLibrary()
    {
        var categories = new[] { "全部" }.Concat(XylFormulaCatalog.Functions.Select(f => f.Category).Distinct()).ToArray();
        foreach (string category in categories)
        {
            var button = EditorPropertyChoices.Button(category, "筛选 " + category + " 函数", () =>
            {
                _selectedCategory = category;
                RefreshLibrary();
            });
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
            _categoryButtons.Children.Add(button);
        }
        _librarySearch.TextChanged += (_, _) => RefreshLibrary();
        var categoryPane = new Border { Background = EditorTheme.PanelHeaderBg, Padding = new Thickness(EditorSpacing.Sm),
            Child = new StackPanel { Spacing = EditorSpacing.Sm, Children = { SectionLabel("分类"), _categoryButtons } } };
        var list = new Grid { RowDefinitions = new("Auto,Auto,*"), RowSpacing = EditorSpacing.Sm, MinHeight = 0, ClipToBounds = true };
        EditorPropertyChoices.Place(list, _librarySearch, 0);
        EditorPropertyChoices.Place(list, _libraryCount, 0, 1);
        var scroll = new ScrollViewer { Content = _libraryRows, MinHeight = 0, VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, AllowAutoHide = false };
        scroll.Resources["ScrollBarThumbBackgroundColor"] = EditorTheme.TextSub;
        scroll.Styles.Add(new Style(s => s.OfType<ScrollBar>().PropertyEquals(ScrollBar.OrientationProperty, Orientation.Vertical))
        {
            Setters = { new Setter(ScrollBar.WidthProperty, 10d), new Setter(ScrollBar.MinWidthProperty, 10d) }
        });
        EditorPropertyChoices.Place(list, scroll, 0, 2);
        var grid = new Grid { ColumnDefinitions = new("96,*"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(grid, categoryPane, 0);
        EditorPropertyChoices.Place(grid, list, 1);
        RefreshLibrary();
        return grid;
    }

    private void RefreshLibrary()
    {
        foreach (var button in _categoryButtons.Children.OfType<Button>())
        {
            bool selected = Equals(button.Content?.ToString(), _selectedCategory);
            button.Background = selected ? EditorButtonPalette.Primary : EditorTheme.PanelBg;
            button.Foreground = selected ? EditorButtonPalette.PrimaryForeground : EditorTheme.TextMain;
            button.BorderBrush = selected ? EditorButtonPalette.Primary : EditorTheme.Border;
        }
        string query = _librarySearch.Text ?? "";
        var functions = XylFormulaCatalog.Functions.Where(f =>
            (_selectedCategory == "全部" || f.Category == _selectedCategory) &&
            (f.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             f.Signature.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             f.Description.Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
        _libraryCount.Text = $"{functions.Length} 个函数";
        _libraryRows.Children.Clear();
        foreach (var function in functions)
        {
            var details = new StackPanel { Spacing = 2 };
            details.Children.Add(new TextBlock { Text = function.Signature, FontWeight = FontWeight.SemiBold,
                Foreground = EditorTheme.TextMain });
            details.Children.Add(new TextBlock { Text = function.Description, FontSize = EditorFontStyles.Caption,
                Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap });
            var button = InsertButton("", function.Signature + " · " + function.Description,
                () => Insert(function.Name + "()", function.Name.Length + 1));
            button.Content = details;
            button.MinHeight = 48;
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
            button.Padding = new Thickness(EditorSpacing.Sm);
            _libraryRows.Children.Add(button);
        }
    }

    private static Button InsertButton(string text, string tip, Action action)
    {
        var button = EditorPropertyChoices.Button(text, tip, action);
        button.Margin = new Thickness(0);
        return button;
    }
}
