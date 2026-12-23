using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildInsertBar()
    {
        var body = new StackPanel { Spacing = 3 };
        body.Children.Add(SectionLabel("运算符"));
        var symbols = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (string token in new[] { "+", "-", "*", "/", "^", "%", "(", ")", ",", "pi", "e", ">", "<", ">=", "<=", "==", "!=", "&&", "||", "!", "true", "false" })
        {
            string label = token switch { "*" => "×", "/" => "÷", "-" => "−", "pi" => "π", ">=" => "≥", "<=" => "≤", "!=" => "≠", _ => token };
            var button = InsertButton(label, "插入 " + token, () => Insert(token));
            button.MinWidth = 28; symbols.Children.Add(button);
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
                TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
            variables.Children.Add(button);
        }
        body.Children.Add(SectionLabel("可引用变量 · 当前值"));
        body.Children.Add(new ScrollViewer { Content = variables, MaxHeight = 76 }); return body;
    }
    private Control BuildLibrary()
    {
        var categories = new[] { "全部" }.Concat(XylFormulaCatalog.Functions.Select(f => f.Category).Distinct()).ToArray();
        var category = EditorPropertyChoices.Choice(categories, 0, 100);
        var search = new TextBox { PlaceholderText = "搜索函数名称或描述" };
        var filter = new StackPanel { Spacing = 5, Children = { category, search } };
        var rows = new StackPanel { Spacing = 3 };
        void Refresh()
        {
            rows.Children.Clear(); string query = search.Text ?? "";
            foreach (var f in XylFormulaCatalog.Functions.Where(f =>
                (category.SelectedIndex <= 0 || f.Category == categories[category.SelectedIndex]) &&
                (f.Signature.Contains(query, StringComparison.OrdinalIgnoreCase) || f.Description.Contains(query, StringComparison.OrdinalIgnoreCase))))
            {
                var button = InsertButton(f.Signature, f.Signature + " · " + f.Description, () => Insert(f.Name + "()", f.Name.Length + 1));
                button.HorizontalAlignment = HorizontalAlignment.Stretch;
                button.HorizontalContentAlignment = HorizontalAlignment.Left;
                button.Height = 34; button.Margin = new Thickness(0);
                var line = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 6 };
                EditorPropertyChoices.Place(line, new TextBlock { Text = f.Signature, VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis }, 0);
                EditorPropertyChoices.Place(line, new TextBlock { Text = f.Description, FontSize = 11,
                    Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center }, 1);
                button.Content = line; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                rows.Children.Add(button);
            }
        }
        category.SelectionChanged += (_, _) => Refresh(); search.TextChanged += (_, _) => Refresh(); Refresh();
        return new StackPanel { Spacing = 4, Children = { filter, new ScrollViewer { Content = rows, Height = 238,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto } } };
    }
    private static Button InsertButton(string text, string tip, Action action)
    {
        var button = EditorPropertyChoices.Button(text, tip, action);
        button.Margin = new Thickness(0, 0, 3, 3); return button;
    }
}