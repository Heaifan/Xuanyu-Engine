using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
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
