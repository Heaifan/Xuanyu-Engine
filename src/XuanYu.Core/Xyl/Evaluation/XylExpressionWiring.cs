namespace XuanYu.Core.Xyl;

public static class XylExpressionWiring
{
    public static string ReplaceVariable(string expression, string previous, string next)
    {
        string replaced = ReplaceVariables(expression, new Dictionary<string, string>(StringComparer.Ordinal) { [previous] = next }, out int count);
        if (count == 0)
            throw new XylModelException("公式中不存在该变量：" + previous);
        return replaced;
    }

    public static string ReplaceVariables(string expression, IReadOnlyDictionary<string, string> renames) =>
        ReplaceVariables(expression, renames, out _);

    private static string ReplaceVariables(string expression, IReadOnlyDictionary<string, string> renames, out int count)
    {
        var edits = new List<(int Position, string Previous, string Next)>();
        XylExpressionDependencies.Walk(XylExpression.Parse(expression).Root, node =>
        {
            if (node is XylVariable variable && renames.TryGetValue(variable.Name, out string? next))
                edits.Add((variable.Position, variable.Name, next));
        });
        count = edits.Count;
        foreach (var edit in edits.OrderByDescending(e => e.Position))
            expression = expression.Remove(edit.Position, edit.Previous.Length).Insert(edit.Position, edit.Next);
        return expression;
    }

    public static bool TryReadCall(string expression, out string alias, out string[] arguments)
    {
        alias = ""; arguments = [];
        if (XylExpression.Parse(expression).Root is not XylCall call) return false;
        alias = call.Name;
        // AST 已确认语法合法；保留每个实参的原始表达式，包括嵌套函数。
        var lexer = new XylLexer(expression[call.Position..]);
        _ = lexer.Read(); var open = lexer.Read();
        int start = call.Position + open.Position + 1, depth = 0;
        var result = new List<string>();
        for (var token = lexer.Read(); token.Kind != XylTokenKind.End; token = lexer.Read())
        {
            int position = call.Position + token.Position;
            if (token.Kind == XylTokenKind.OpenParenthesis) depth++;
            else if (token.Kind == XylTokenKind.CloseParenthesis && depth > 0) depth--;
            else if (depth == 0 && token.Kind is XylTokenKind.Comma or XylTokenKind.CloseParenthesis)
            {
                string value = expression[start..position].Trim();
                if (value.Length > 0) result.Add(value);
                start = position + 1;
                if (token.Kind == XylTokenKind.CloseParenthesis) break;
            }
        }
        arguments = result.ToArray(); return true;
    }
}