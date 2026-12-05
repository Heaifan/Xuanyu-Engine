namespace XuanYu.Core.Xyl;

internal sealed partial class XylParser
{
    private readonly XylLexer _lexer;
    private XylToken _current;

    public XylParser(string source)
    {
        _lexer = new XylLexer(source);
        _current = _lexer.Read();
    }

    public XylNode Parse()
    {
        XylNode root = ParseExpression(0);
        if (_current.Kind != XylTokenKind.End)
            throw new XylException($"意外的标记：{_current.Text}", _current.Position);
        return root;
    }

    private XylNode ParseExpression(int minimum)
    {
        XylNode left = ParsePrefix();
        while (Binding(_current.Kind) is { } power && power.Left >= minimum)
        {
            XylToken op = Take();
            left = new XylBinary(op.Kind, left, ParseExpression(power.Right), op.Position);
        }
        return left;
    }

    private XylToken Take()
    {
        XylToken token = _current;
        _current = _lexer.Read();
        return token;
    }

    // 乘方右结合，并且比一元正负号（30）结合得更紧。
    private static (int Left, int Right)? Binding(XylTokenKind kind) => kind switch
    {
        XylTokenKind.Or => (1, 2),
        XylTokenKind.And => (3, 4),
        XylTokenKind.Equal or XylTokenKind.NotEqual => (5, 6),
        XylTokenKind.Greater or XylTokenKind.GreaterEqual or
            XylTokenKind.Less or XylTokenKind.LessEqual => (7, 8),
        XylTokenKind.Plus or XylTokenKind.Minus => (10, 11),
        XylTokenKind.Multiply or XylTokenKind.Divide or XylTokenKind.Remainder => (20, 21),
        XylTokenKind.Power => (40, 40),
        _ => null
    };
}