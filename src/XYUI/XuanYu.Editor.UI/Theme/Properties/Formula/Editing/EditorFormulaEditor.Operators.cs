using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private void FormatOperatorInput(TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || !e.Text.Any(IsOperatorCharacter)) return;
        int start = _expression.SelectionLength > 0 ? _expression.SelectionStart : _expression.CaretOffset;
        string source = _expression.Text ?? "";
        int end = start + _expression.SelectionLength;
        string candidate = source[..start] + e.Text + source[end..];
        string formatted = FormatFormulaOperators(candidate);
        if (formatted == candidate) return;
        e.Handled = true;
        ApplyFormattedExpression(source, formatted, candidate, start + e.Text.Length, false);
    }

    private void FormatPastedExpression()
    {
        string source = _expression.Text ?? "";
        string formatted = FormatFormulaOperators(source);
        if (formatted != source)
            ApplyFormattedExpression(source, formatted, source, _expression.CaretOffset, true);
    }

    private void ApplyFormattedExpression(string source, string formatted, string caretSource,
        int caretOffset, bool continueUndo)
    {
        int prefix = 0;
        while (prefix < source.Length && prefix < formatted.Length && source[prefix] == formatted[prefix]) prefix++;
        int suffix = 0;
        while (suffix < source.Length - prefix && suffix < formatted.Length - prefix &&
               source[^(suffix + 1)] == formatted[^(suffix + 1)]) suffix++;
        if (continueUndo) _expression.Document.UndoStack.StartContinuedUndoGroup();
        try
        {
            _expression.Document.Replace(prefix, source.Length - prefix - suffix,
                formatted.Substring(prefix, formatted.Length - prefix - suffix));
        }
        finally
        {
            if (continueUndo) _expression.Document.UndoStack.EndUndoGroup();
        }
        int caret = Math.Clamp(caretOffset, 0, caretSource.Length);
        _expression.CaretOffset = FormatFormulaOperators(caretSource[..caret]).Length;
    }

    private static bool IsOperatorCharacter(char value) =>
        value is '+' or '-' or '*' or '/' or '%' or '^' or '>' or '<' or '=' or '!' or '&' or '|';

    private static bool IsOperatorPair(char first, char second) =>
        (second == '=' && first is ('>' or '<' or '=' or '!')) ||
        (second == '&' && first == '&') ||
        (second == '|' && first == '|');

    private static bool IsPrefixOperator(char value) =>
        value is '(' or ',' or '+' or '-' or '*' or '/' or '%' or '^' or
            '>' or '<' or '=' or '!' or '&' or '|';

    private void Insert(string value, int? caret = null)
    {
        string source = _expression.Text ?? "";
        int start = _expression.SelectionLength > 0 ? _expression.SelectionStart : _expression.CaretOffset;
        int length = _expression.SelectionLength;
        string inserted = value;
        int nextOffset = caret ?? value.Length;
        if (IsFormulaOperator(value))
        {
            int previous = start - 1;
            while (previous >= 0 && char.IsWhiteSpace(source[previous])) previous--;
            bool unary = value == "!" || (value is "+" or "-" &&
                (previous < 0 || IsPrefixOperator(source[previous])));
            if (!unary)
            {
                int left = start;
                int right = start + length;
                while (left > 0 && char.IsWhiteSpace(source[left - 1])) left--;
                while (right < source.Length && char.IsWhiteSpace(source[right])) right++;
                start = left; length = right - left;
                inserted = $" {value} "; nextOffset = inserted.Length;
            }
        }
        _expression.Document.Replace(start, length, inserted);
        _expression.Focus();
        _expression.CaretOffset = start + nextOffset;
    }

    private static bool IsFormulaOperator(string value) =>
        value is "+" or "-" or "*" or "/" or "%" or "^" or
            ">" or ">=" or "<" or "<=" or "==" or "!=" or "&&" or "||" or "!";
}
