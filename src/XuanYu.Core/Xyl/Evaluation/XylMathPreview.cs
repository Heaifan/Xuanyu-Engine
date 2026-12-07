namespace XuanYu.Core.Xyl;

public enum XylMathKind { Text, Sequence, Fraction, Power, Radical }

public sealed record XylMathPreview(XylMathKind Kind, string Text, IReadOnlyList<XylMathPreview> Children)
{
    public static XylMathPreview Parse(string source, IReadOnlySet<string>? modelNames = null) =>
        Build(new XylParser(source).Parse(), source, modelNames);
    private static XylMathPreview TextPart(string text) => new(XylMathKind.Text, text, []);
    private static XylMathPreview Group(XylMathKind kind, params XylMathPreview[] children) => new(kind, "", children);
    private static XylMathPreview Sequence(params XylMathPreview[] children) => Group(XylMathKind.Sequence, children);
    private static XylMathPreview Parenthesize(XylMathPreview value) => Sequence(TextPart("("), value, TextPart(")"));

    private static XylMathPreview Build(XylNode node, string source, IReadOnlySet<string>? modelNames) => node switch
    {
        XylLiteral literal => TextPart(Literal(literal, source)),
        XylVariable variable => TextPart(variable.Name),
        XylUnary unary => Parenthesize(Sequence(TextPart(Symbol(unary.Operator)), Build(unary.Operand, source, modelNames))),
        XylBinary binary => Binary(binary, source, modelNames),
        XylCall call => Call(call, source, modelNames),
        _ => throw new InvalidOperationException("未知数学预览节点。")
    };
    private static string Literal(XylLiteral literal, string source)
    {
        if (literal.Value.IsBoolean) return literal.Value.AsBoolean() ? "true" : "false";
        string token = new XylLexer(source[literal.Position..]).Read().Text;
        return token is "pi" or "π" ? "π" : token == "e" ? "e" : token;
    }
    private static XylMathPreview Binary(XylBinary node, string source, IReadOnlySet<string>? modelNames)
    {
        var left = Build(node.Left, source, modelNames); var right = Build(node.Right, source, modelNames);
        return node.Operator switch
        {
            XylTokenKind.Divide => Group(XylMathKind.Fraction, left, right),
            XylTokenKind.Power => Group(XylMathKind.Power, Parenthesize(left), right),
            _ => Parenthesize(Sequence(left, TextPart(" " + Symbol(node.Operator) + " "), right))
        };
    }
    private static XylMathPreview Call(XylCall node, string source, IReadOnlySet<string>? modelNames)
    {
        bool model = modelNames?.Contains(node.Name) == true;
        if (!model) XylFunctions.RequireArity(node, XylFormulaCatalog.Arity(node));
        var args = node.Arguments.Select(arg => Build(arg, source, modelNames)).ToArray();
        if (!model && node.Name == "sqrt") return Group(XylMathKind.Radical, args[0]);
        if (!model && node.Name == "pow") return Group(XylMathKind.Power, Parenthesize(args[0]), args[1]);
        if (!model && node.Name == "exp") return Group(XylMathKind.Power, TextPart("e"), args[0]);
        var parts = new List<XylMathPreview> { TextPart(node.Name + "(") };
        for (int i = 0; i < args.Length; i++) { if (i > 0) parts.Add(TextPart(", ")); parts.Add(args[i]); }
        parts.Add(TextPart(")")); return Sequence(parts.ToArray());
    }
    private static string Symbol(XylTokenKind kind) => kind switch
    {
        XylTokenKind.Plus => "+", XylTokenKind.Minus => "−", XylTokenKind.Multiply => "×",
        XylTokenKind.Remainder => "%", XylTokenKind.Greater => ">", XylTokenKind.Less => "<",
        XylTokenKind.GreaterEqual => "≥", XylTokenKind.LessEqual => "≤", XylTokenKind.Equal => "=",
        XylTokenKind.NotEqual => "≠", XylTokenKind.And => "∧", XylTokenKind.Or => "∨", XylTokenKind.Not => "¬",
        _ => throw new InvalidOperationException("未知运算符。")
    };
}