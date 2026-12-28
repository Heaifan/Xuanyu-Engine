using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildTools()
    {
        var tools = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = EditorSpacing.Xs };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Sm };
        var symbols = BuildSymbols();
        var viewport = new ScrollViewer { Content = symbols, MaxHeight = 80, IsVisible = true };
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
                    item.Background = active ? EditorButtonPalette.Primary : EditorTheme.PanelBg;
                    item.Foreground = active ? EditorButtonPalette.PrimaryForeground : EditorTheme.TextMain;
                }
            });
            if (label == "运算符")
            {
                button.Background = EditorButtonPalette.Primary;
                button.Foreground = EditorButtonPalette.PrimaryForeground;
            }
            row.Children.Add(button);
        }
        AddTool("运算符", symbols);
        AddTool($"变量 ({_variableNames.Count})", BuildVariables());
        AddTool("高级模式", BuildAdvancedPanel());
        tools.Children.Add(row);
        EditorPropertyChoices.Place(tools, viewport, 0, 1);
        return tools;
    }

    private Control BuildSymbols()
    {
        var symbols = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (string token in new[] { "+", "-", "*", "/", "^", "%", "(", ")", ",", "pi", "e", ">", "<", ">=", "<=", "==", "!=", "&&", "||", "!", "true", "false" })
        {
            string label = token switch { "*" => "×", "/" => "÷", "-" => "−", "pi" => "π", ">=" => "≥", "<=" => "≤", "!=" => "≠", _ => token };
            var button = InsertButton(label, "插入 " + token, () => Insert(token));
            button.MinWidth = 28;
            button.Margin = new Thickness(0, 0, 4, 4);
            symbols.Children.Add(button);
        }
        return symbols;
    }

    private Control BuildVariables()
    {
        if (_variableNames.Count == 0)
            return new TextBlock { Text = "当前上下文没有可引用的变量", Foreground = EditorTheme.TextSub };
        var variables = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (string name in _variableNames)
        {
            string formatted = _variables.TryGetValue(name, out var value)
                ? (value.IsBoolean ? (value.AsBoolean() ? "true" : "false") :
                    value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture)) : "待计算";
            var button = InsertButton(name + " = " + formatted, "插入变量 " + name + " · 当前值 " + formatted, () => Insert(name));
            button.MaxWidth = 350;
            button.Content = new TextBlock { Text = name + " = " + formatted,
                TextTrimming = TextTrimming.CharacterEllipsis };
            button.Margin = new Thickness(0, 0, 4, 4);
            variables.Children.Add(button);
        }
        return variables;
    }

}
