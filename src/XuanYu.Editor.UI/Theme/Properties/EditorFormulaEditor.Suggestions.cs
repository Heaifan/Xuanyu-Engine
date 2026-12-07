using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly WrapPanel _suggestions = new() { Orientation = Orientation.Horizontal };
    private void RefreshSuggestions()
    {
        _suggestions.Children.Clear();
        string source = _expression.Text ?? "";
        int end = Math.Clamp(_expression.CaretIndex, 0, source.Length), start = end;
        while (start > 0 && (char.IsLetterOrDigit(source[start - 1]) || source[start - 1] == '_')) start--;
        string prefix = source[start..end];
        if (prefix.Length == 0 || (!char.IsLetter(prefix[0]) && prefix[0] != '_')) return;
        var choices = _variableNames.Select(n => (Name: n, Function: false))
            .Concat(XylFormulaCatalog.Functions.Select(f => (Name: f.Name, Function: true)))
            .Concat((_modelNames ?? new HashSet<string>()).Select(n => (Name: n, Function: true)))
            .Where(c => c.Name != prefix && c.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Take(8);
        foreach (var choice in choices)
        {
            string text = choice.Function ? choice.Name + "()" : choice.Name;
            int caret = choice.Function ? text.Length - 1 : text.Length;
            _suggestions.Children.Add(InsertButton(text, "补全 " + prefix, () =>
            {
                _expression.SelectionStart = start; _expression.SelectionEnd = end;
                Insert(text, caret);
            }));
        }
    }
}