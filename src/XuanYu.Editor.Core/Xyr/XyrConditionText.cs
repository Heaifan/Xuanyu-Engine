namespace XuanYu.Editor.Xyr;

public static class XyrConditionText
{
    public static string Compose(string left, string op, string right) => $"{Operand(left)} {op} {Operand(right)}";

    public static bool TrySplit(string source, out string left, out string op, out string right)
    {
        left = op = right = "";
        int depth = 0, index = -1, length = 0;
        for (int i = 0; i < source.Length; i++)
        {
            char ch = source[i];
            if (ch == '(') { depth++; continue; }
            if (ch == ')') { if (--depth < 0) return false; continue; }
            if (depth != 0) continue;
            if (ch is '&' or '|') return false;
            bool equal = i + 1 < source.Length && source[i + 1] == '=';
            if (ch is not ('<' or '>') && !(equal && (ch is '=' or '!'))) continue;
            if (index >= 0) return false;
            index = i; length = equal ? 2 : 1; i += length - 1;
        }
        if (depth != 0 || index < 0) return false;
        left = source[..index].Trim(); op = source.Substring(index, length); right = source[(index + length)..].Trim();
        if (left.Length == 0 || right.Length == 0) return false;
        if (IsWrapped(left)) left = left[1..^1].Trim();
        if (IsWrapped(right)) right = right[1..^1].Trim();
        return left.Length > 0 && right.Length > 0;
    }

    private static string Operand(string source)
    {
        string text = source.Trim();
        return text.All(c => char.IsLetterOrDigit(c) || c is '_' or '.') || IsWrapped(text) ? text : $"({text})";
    }

    private static bool IsWrapped(string text)
    {
        if (text.Length < 2 || text[0] != '(' || text[^1] != ')') return false;
        int depth = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            if (text[i] == ')' && --depth == 0) return i == text.Length - 1;
        }
        return false;
    }
}