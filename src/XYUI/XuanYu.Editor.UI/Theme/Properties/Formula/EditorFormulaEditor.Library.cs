using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly StackPanel _categoryButtons = new() { Spacing = EditorSpacing.Xs };
    private readonly StackPanel _libraryRows = new();
    private readonly TextBox _librarySearch = new() { PlaceholderText = "搜索函数名称或说明" };
    private readonly TextBlock _libraryCount = new() { Foreground = EditorTheme.TextSub };
    private string _selectedCategory = "全部";

    private Control BuildLibrary()
    {
        var functionPane = BuildFunctionLibrary();
        var variablePane = BuildVariables();
        var functionTab = EditorPropertyChoices.Button("函数库", "显示函数库", () => { });
        var variableTab = EditorPropertyChoices.Button("变量库", "显示变量库", () => { });
        functionTab.Click += (_, _) =>
        {
            functionPane.IsVisible = true;
            variablePane.IsVisible = false;
            PaintLibraryTabs(functionTab, variableTab, true);
        };
        variableTab.Click += (_, _) =>
        {
            functionPane.IsVisible = false;
            variablePane.IsVisible = true;
            PaintLibraryTabs(functionTab, variableTab, false);
        };
        functionTab.HorizontalContentAlignment = HorizontalAlignment.Center;
        variableTab.HorizontalContentAlignment = HorizontalAlignment.Center;
        var tabs = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = EditorSpacing.Xs };
        EditorPropertyChoices.Place(tabs, functionTab, 0);
        EditorPropertyChoices.Place(tabs, variableTab, 1);

        var content = new Grid { MinHeight = 0 };
        content.Children.Add(functionPane);
        content.Children.Add(variablePane);
        variablePane.IsVisible = false;
        PaintLibraryTabs(functionTab, variableTab, true);

        var root = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = EditorSpacing.Sm, MinHeight = 0 };
        EditorPropertyChoices.Place(root, tabs, 0);
        EditorPropertyChoices.Place(root, content, 0, 1);
        return root;
    }

    private void PaintLibraryTabs(Button functionTab, Button variableTab, bool functions)
    {
        functionTab.Background = functions ? EditorButtonPalette.Selected : EditorTheme.PanelBg;
        functionTab.Foreground = functions ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
        functionTab.BorderBrush = functions ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
        variableTab.Background = functions ? EditorTheme.PanelBg : EditorButtonPalette.Selected;
        variableTab.Foreground = functions ? EditorTheme.TextMain : EditorButtonPalette.SelectedForeground;
        variableTab.BorderBrush = functions ? EditorTheme.Border : EditorButtonPalette.SelectedForeground;
        functionTab.FontWeight = functions ? FontWeight.SemiBold : FontWeight.Normal;
        variableTab.FontWeight = functions ? FontWeight.Normal : FontWeight.SemiBold;
    }

    private Grid BuildFunctionLibrary()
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
        var categoryPane = new Border
        {
            CornerRadius = EditorControlStyles.Radius,
            Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(EditorSpacing.Sm),
            Child = new StackPanel { Spacing = EditorSpacing.Sm, Children = { SectionLabel("函数分类"), _categoryButtons } }
        };
        var list = new Grid { RowDefinitions = new("Auto,Auto,*,Auto"), RowSpacing = EditorSpacing.Sm, MinHeight = 0, ClipToBounds = true };
        EditorPropertyChoices.Place(list, _librarySearch, 0);
        EditorPropertyChoices.Place(list, _libraryCount, 0, 1);
        EditorPropertyChoices.Place(list, BuildLibraryScrollHost(), 0, 2);
        EditorPropertyChoices.Place(list, new TextBlock
        {
            Text = "悬停显示插入 · 点击插入表达式",
            FontSize = EditorFontStyles.Caption,
            Foreground = EditorTheme.TextSub,
            TextWrapping = TextWrapping.Wrap
        }, 0, 3);
        var grid = new Grid { ColumnDefinitions = new("96,*"), ColumnSpacing = EditorSpacing.Sm, MinHeight = 0 };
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
            button.Background = selected ? EditorButtonPalette.Selected : EditorTheme.PanelBg;
            button.Foreground = selected ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
            button.BorderBrush = selected ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
            button.FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal;
            button.Height = 28;
        }
        string query = _librarySearch.Text?.Trim() ?? "";
        var functions = XylFormulaCatalog.Functions.Where(f =>
            (_selectedCategory == "全部" || f.Category == _selectedCategory) &&
            (f.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             f.Signature.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             f.Description.Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
        _libraryCount.Text = $"{functions.Length} 个函数 · 点击插入";
        _libraryViewer.Offset = default;
        _refreshSelectedCard = null;
        _libraryRows.Children.Clear();
        if (functions.Length == 0)
            _libraryRows.Children.Add(new TextBlock
            {
                Text = "无匹配项，请更换分类或关键词",
                TextWrapping = TextWrapping.Wrap,
                Foreground = EditorTheme.TextSub
            });
        foreach (var function in functions)
            _libraryRows.Children.Add(BuildFunctionCard(function.Name, function.Signature, function.Description, function.Category));
    }

    private static Button InsertButton(string text, string tip, Action action)
    {
        var button = EditorPropertyChoices.Button(text, tip, action);
        button.Margin = new Thickness(0);
        return button;
    }
}