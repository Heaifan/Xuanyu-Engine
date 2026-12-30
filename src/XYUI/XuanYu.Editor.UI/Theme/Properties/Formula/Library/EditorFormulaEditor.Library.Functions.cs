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
    private bool _showFunctionCurves;
    private string _selectedCategory = "全部";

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
        var curveToggle = EditorPropertyChoices.Button("曲线预览", "按需显示函数卡片曲线", () => { });
        curveToggle.Click += (_, _) =>
        {
            _showFunctionCurves = !_showFunctionCurves;
            curveToggle.Content = _showFunctionCurves ? "曲线预览（开）" : "曲线预览";
            RefreshLibrary();
        };
        curveToggle.Padding = new Thickness(6, 2);
        curveToggle.Height = 24;
        var countHeader = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Xs };
        EditorPropertyChoices.Place(countHeader, _libraryCount, 0);
        EditorPropertyChoices.Place(countHeader, curveToggle, 1);
        var list = new Grid { RowDefinitions = new("Auto,Auto,*,Auto"), RowSpacing = EditorSpacing.Sm, MinHeight = 0, ClipToBounds = true };
        EditorPropertyChoices.Place(list, _librarySearch, 0);
        EditorPropertyChoices.Place(list, countHeader, 0, 1);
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
}
