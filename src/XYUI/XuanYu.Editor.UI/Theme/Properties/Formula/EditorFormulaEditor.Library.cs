using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly StackPanel _categoryButtons = new() { Spacing = EditorSpacing.Xs };
    private readonly StackPanel _libraryRows = new() { Spacing = EditorSpacing.Xs };
    private readonly TextBox _librarySearch = new() { PlaceholderText = "搜索函数名称或说明" };
    private readonly TextBlock _libraryCount = new() { Foreground = EditorTheme.TextSub };
    private string _selectedCategory = "全部";

    private Control BuildInsertBar()
    {
        var body = new StackPanel { Spacing = EditorSpacing.Sm };
        body.Children.Add(SectionLabel("运算符"));
        var symbols = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (string token in new[] { "+", "-", "*", "/", "^", "%", "(", ")", ",", "pi", "e", ">", "<", ">=", "<=", "==", "!=", "&&", "||", "!", "true", "false" })
        {
            string label = token switch { "*" => "×", "/" => "÷", "-" => "−", "pi" => "π", ">=" => "≥", "<=" => "≤", "!=" => "≠", _ => token };
            var button = InsertButton(label, "插入 " + token, () => Insert(token));
            button.MinWidth = 28;
            symbols.Children.Add(button);
        }
        body.Children.Add(symbols);
        var variables = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (string name in _variableNames)
        {
            string formatted = _variables.TryGetValue(name, out var value)
                ? (value.IsBoolean ? (value.AsBoolean() ? "true" : "false") :
                    value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture)) : "待计算";
            var button = InsertButton(name + " = " + formatted, "插入变量 " + name + " · 当前值 " + formatted, () => Insert(name));
            button.MaxWidth = 390;
            button.Content = new TextBlock { Text = name + " = " + formatted,
                TextTrimming = TextTrimming.CharacterEllipsis };
            variables.Children.Add(button);
        }
        body.Children.Add(SectionLabel("可引用变量 · 当前值"));
        body.Children.Add(new ScrollViewer { Content = variables, MaxHeight = 76 });
        return body;
    }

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
        var list = new Grid { RowDefinitions = new("Auto,Auto,*"), RowSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(list, _librarySearch, 0);
        EditorPropertyChoices.Place(list, _libraryCount, 0, 1);
        var scroll = new ScrollViewer { Content = _libraryRows, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        EditorPropertyChoices.Place(list, scroll, 0, 2);
        var grid = new Grid { ColumnDefinitions = new("112,*"), ColumnSpacing = EditorSpacing.Sm };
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
