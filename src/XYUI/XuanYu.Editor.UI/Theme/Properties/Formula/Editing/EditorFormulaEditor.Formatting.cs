using System.Text;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private static string FormatFormulaOperators(string source)
    {
        var result = new StringBuilder(source.Length + 16);
        bool unaryPosition = true;
        for (int i = 0; i < source.Length;)
        {
            char value = source[i];
            if (char.IsWhiteSpace(value)) { result.Append(value); i++; continue; }
            if (char.IsDigit(value) || value == '.')
            {
                int end = NumberEnd(source, i);
                result.Append(source, i, end - i); i = end; unaryPosition = false; continue;
            }
            if (char.IsLetter(value) || value == '_')
            {
                int end = i + 1;
                while (end < source.Length && (char.IsLetterOrDigit(source[end]) || source[end] == '_')) end++;
                result.Append(source, i, end - i); i = end; unaryPosition = false; continue;
            }
            if (value is '(' or ',') { result.Append(value); i++; unaryPosition = true; continue; }
            if (value == ')') { result.Append(value); i++; unaryPosition = false; continue; }
            int operatorStart = i;
            string op = ReadOperator(source, ref i);
            if (op.Length == 0) { result.Append(value); i = operatorStart + 1; unaryPosition = value == '!' ; continue; }
            if (op == "!" || ((op == "+" || op == "-") && unaryPosition))
            {
                result.Append(op); unaryPosition = true; continue;
            }
            AppendBinary(result, op);
            while (i < source.Length && char.IsWhiteSpace(source[i])) i++;
            unaryPosition = true;
        }
        return result.ToString();
    }

    private static int NumberEnd(string source, int start)
    {
        int i = start;
        while (i < source.Length && char.IsAsciiDigit(source[i])) i++;
        if (i < source.Length && source[i] == '.')
        {
            i++;
            while (i < source.Length && char.IsAsciiDigit(source[i])) i++;
        }
        if (i < source.Length && source[i] is 'e' or 'E')
        {
            int exponent = i + 1;
            if (exponent < source.Length && source[exponent] is '+' or '-') exponent++;
            int digits = exponent;
            while (exponent < source.Length && char.IsAsciiDigit(source[exponent])) exponent++;
            if (exponent > digits) i = exponent;
        }
        return i;
    }

    private static string ReadOperator(string source, ref int index)
    {
        char first = source[index++];
        if (first is not ('>' or '<' or '=' or '!' or '&' or '|')) return
            first is '+' or '-' or '*' or '/' or '%' or '^' ? first.ToString() : "";
        int second = index;
        while (second < source.Length && char.IsWhiteSpace(source[second])) second++;
        if (second < source.Length && (first, source[second]) is
            ( '>', '=') or ('<', '=') or ('=', '=') or ('!', '=') or ('&', '&') or ('|', '|'))
        {
            index = second + 1;
            return string.Concat(first, source[second]);
        }
        return first is '>' or '<' ? first.ToString() : "";
    }

    private static void AppendBinary(StringBuilder result, string op)
    {
        while (result.Length > 0 && char.IsWhiteSpace(result[^1])) result.Length--;
        if (result.Length > 0) result.Append(' ');
        result.Append(op).Append(' ');
    }
}
