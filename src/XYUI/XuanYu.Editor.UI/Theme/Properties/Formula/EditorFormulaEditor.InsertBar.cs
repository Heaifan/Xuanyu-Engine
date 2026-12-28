using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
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

}
