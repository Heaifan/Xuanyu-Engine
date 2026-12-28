using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildOperatorGroups()
    {
        var groups = new WrapPanel { Orientation = Orientation.Horizontal };
        AddOperatorGroup(groups, "算术", new[] { "+", "-", "*", "/", "^", "%" });
        AddOperatorGroup(groups, "比较", new[] { ">", "<", ">=", "<=", "==", "!=" });
        AddOperatorGroup(groups, "逻辑", new[] { "&&", "||", "!" });
        AddOperatorGroup(groups, "括号与其他", new[] { "(", ")", ",", "pi", "e", "true", "false" });
        return groups;
    }

    private void AddOperatorGroup(Panel parent, string title, IEnumerable<string> tokens)
    {
        var group = new StackPanel { Spacing = EditorSpacing.Xs, Margin = new Thickness(0, 0, EditorSpacing.Md, EditorSpacing.Xs) };
        group.Children.Add(SectionLabel(title));
        var buttons = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (string token in tokens)
        {
            string label = token switch { "*" => "×", "/" => "÷", "-" => "−", "pi" => "π", ">=" => "≥", "<=" => "≤", "!=" => "≠", _ => token };
            var button = InsertButton(label, "插入 " + token, () => Insert(token));
            button.MinWidth = 30;
            button.Height = 26;
            button.Padding = new Thickness(EditorSpacing.Sm, 0);
            button.Background = EditorTheme.PanelBg;
            button.BorderBrush = EditorTheme.Border;
            button.CornerRadius = EditorControlStyles.RadiusCompact;
            button.Margin = new Thickness(0, 0, EditorSpacing.Xs, EditorSpacing.Xs);
            buttons.Children.Add(button);
        }
        group.Children.Add(buttons);
        parent.Children.Add(group);
    }
}
