using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private void FormatOperatorInput(TextInputEventArgs e)
    {
        if (e.Text?.Length != 1) return;

        char input = e.Text[0];
        int start = _expression.SelectionLength > 0 ? _expression.SelectionStart : _expression.CaretOffset;
        int end = start + _expression.SelectionLength;
        string source = _expression.Text ?? "";
        int previous = start - 1;
        while (previous >= 0 && char.IsWhiteSpace(source[previous])) previous--;

        if (previous >= 0 && IsOperatorPair(source[previous], input))
        {
            int left = previous;
            int right = end;
            while (left > 0 && char.IsWhiteSpace(source[left - 1])) left--;
            while (right < source.Length && char.IsWhiteSpace(source[right])) right++;
            _expression.Select(left, right - left);
            e.Text = $" {source[previous]}{input} ";
            return;
        }

        if (input is '&' or '|' or '=') return;
        if (input is not ('+' or '-' or '*' or '/' or '%' or '^' or '>' or '<')) return;

        if (input is '+' or '-')
        {
            if (previous < 0 || IsPrefixOperator(source[previous])) return;
        }

        int operatorLeft = start;
        int operatorRight = end;
        while (operatorLeft > 0 && char.IsWhiteSpace(source[operatorLeft - 1])) operatorLeft--;
        while (operatorRight < source.Length && char.IsWhiteSpace(source[operatorRight])) operatorRight++;
        _expression.Select(operatorLeft, operatorRight - operatorLeft);
        e.Text = $" {input} ";
    }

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
                start = left;
                length = right - left;
                inserted = $" {value} ";
                nextOffset = inserted.Length;
            }
        }

        _expression.Document.Replace(start, length, inserted);
        int next = start + nextOffset; _expression.Focus();
        _expression.CaretOffset = next;
    }

    private static bool IsFormulaOperator(string value) =>
        value is "+" or "-" or "*" or "/" or "%" or "^" or
            ">" or ">=" or "<" or "<=" or "==" or "!=" or "&&" or "||" or "!";
}
