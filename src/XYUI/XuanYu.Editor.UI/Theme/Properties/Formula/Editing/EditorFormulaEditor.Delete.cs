using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private bool TryDeleteOperator(KeyEventArgs e)
    {
        if (!_expression.IsKeyboardFocusWithin || e.Source is Avalonia.Controls.TextBox ||
            e.KeyModifiers != KeyModifiers.None || _expression.SelectionLength != 0 ||
            e.Key is not (Key.Back or Key.Delete)) return false;

        string source = _expression.Text ?? "";
        int caret = _expression.CaretOffset;
        bool back = e.Key == Key.Back;
        int index = back ? caret - 1 : caret;
        int step = back ? -1 : 1;
        while (index >= 0 && index < source.Length && source[index] is ' ' or '\t') index += step;
        if (index < 0 || index >= source.Length) return false;

        int left = index, right = index + 1;
        if (index > 0 && IsOperatorPair(source[index - 1], source[index])) left--;
        else if (right < source.Length && IsOperatorPair(source[index], source[right])) right++;
        string token = source[left..right];
        if (!IsFormulaOperator(token)) return false;

        int previous = left - 1;
        while (previous >= 0 && char.IsWhiteSpace(source[previous])) previous--;
        bool unary = token == "!" || (token is "+" or "-" &&
            (previous < 0 || IsPrefixOperator(source[previous])));
        string replacement = "";
        if (!unary)
        {
            while (left > 0 && source[left - 1] is ' ' or '\t') left--;
            while (right < source.Length && source[right] is ' ' or '\t') right++;
            // Keep neighboring operands separated instead of merging their identifiers.
            if (left > 0 && right < source.Length &&
                source[left - 1] is not ('(' or '\n' or '\r') &&
                source[right] is not (')' or ',' or '\n' or '\r'))
                replacement = " ";
        }
        _expression.Document.Replace(left, right - left, replacement);
        _expression.CaretOffset = left + (back ? replacement.Length : 0);
        e.Handled = true;
        return true;
    }
}
