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
    private string TypeOf(string name)
    {
        if (!_variables.TryGetValue(name, out var value)) return "待运行";
        return value.IsBoolean ? "布尔" : "数值";
    }

    private string ValueOf(string name)
    {
        if (!_variables.TryGetValue(name, out var value)) return "待计算";
        return value.IsBoolean
            ? (value.AsBoolean() ? "true" : "false")
            : value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
    }

    private string[] VariableCategories()
    {
        var categories = new List<string> { "全部" };
        if (_variableNames.Any(name => TypeOf(name) == "数值")) categories.Add("数值");
        if (_variableNames.Any(name => TypeOf(name) == "布尔")) categories.Add("布尔");
        if (_variableNames.Any(name => _variables.ContainsKey(name))) categories.Add("当前可用");
        if (_variableNames.Any(name => !_variables.ContainsKey(name))) categories.Add("待运行");
        return categories.ToArray();
    }

    private static void PaintVariableCategories(StackPanel categoryButtons, string selectedCategory)
    {
        foreach (var button in categoryButtons.Children.OfType<Button>())
        {
            bool selected = Equals(button.Content?.ToString(), selectedCategory);
            button.Background = selected ? EditorButtonPalette.Selected : EditorTheme.PanelBg;
            button.Foreground = selected ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
            button.BorderBrush = selected ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
            button.FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal;
            button.Height = 26;
        }
    }

    private void RefreshVariables(StackPanel rows, string? searchText, string selectedCategory, TextBlock count, VariableSelection selection, Action paintCategories)
    {
        rows.Children.Clear();
        selection.Painters.Clear();
        string query = searchText?.Trim() ?? "";
        var names = _variableNames.Where(name =>
        {
            bool categoryMatch = selectedCategory switch
            {
                "数值" => TypeOf(name) == "数值",
                "布尔" => TypeOf(name) == "布尔",
                "当前可用" => _variables.ContainsKey(name),
                "待运行" => !_variables.ContainsKey(name),
                _ => true
            };
            return categoryMatch && name.Contains(query, StringComparison.OrdinalIgnoreCase);
        }).ToArray();
        count.Text = $"{names.Length} / {_variableNames.Count} 个变量";

        if (names.Length == 0)
        {
            rows.Children.Add(new Border
            {
                Background = EditorTheme.PanelBg,
                BorderBrush = EditorTheme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = EditorControlStyles.Radius,
                Padding = new Thickness(EditorSpacing.Md),
                Child = new TextBlock
                {
                    Text = _variableNames.Count == 0 ? "暂无变量" : "没有匹配的变量，请调整搜索或分类",
                    Foreground = EditorTheme.TextSub,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                }
            });
            return;
        }

        foreach (string name in names)
            rows.Children.Add(BuildVariableCard(name, selection));
        paintCategories();
    }
}
