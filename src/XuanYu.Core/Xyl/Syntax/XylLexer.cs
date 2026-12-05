namespace XuanYu.Core.Xyl;

internal sealed class XylLexer(string source)
{
    private int _position;

    public XylToken Read()
    {
        while (_position < source.Length && char.IsWhiteSpace(source[_position]))
            _position++;
        int start = _position;
        if (_position == source.Length)
            return new XylToken(XylTokenKind.End, string.Empty, start);
        char current = source[_position++];
        if (char.IsAsciiDigit(current) || current == '.')
            return ReadNumber(start, current);
        if (char.IsLetter(current) || current == '_')
            return ReadName(start);
        return ReadSymbol(start, current);
    }

    private XylToken ReadNumber(int start, char first)
    {
        ConsumeDigits();
        if (first != '.' && Consume('.'))
            ConsumeDigits();
        if (Consume('e') || Consume('E'))
        {
            if (!Consume('+')) Consume('-');
            int exponent = _position;
            ConsumeDigits();
            if (_position == exponent)
                throw new XylException("科学计数法缺少指数。", exponent);
        }
        return new XylToken(XylTokenKind.Number, source[start.._position], start);
    }

    private XylToken ReadName(int start)
    {
        while (_position < source.Length &&
               (char.IsLetterOrDigit(source[_position]) || source[_position] == '_'))
            _position++;
        return new XylToken(XylTokenKind.Name, source[start.._position], start);
    }

    private void ConsumeDigits()
    {
        while (_position < source.Length && char.IsAsciiDigit(source[_position]))
            _position++;
    }

    private bool Consume(char expected)
    {
        if (_position >= source.Length || source[_position] != expected)
            return false;
        _position++;
        return true;
    }

    private XylToken ReadSymbol(int start, char symbol)
    {
        XylTokenKind kind = symbol switch
        {
            '+' => XylTokenKind.Plus,
            '-' => XylTokenKind.Minus,
            '*' => XylTokenKind.Multiply,
            '/' => XylTokenKind.Divide,
            '%' => XylTokenKind.Remainder,
            '^' => XylTokenKind.Power,
            '(' => XylTokenKind.OpenParenthesis,
            ')' => XylTokenKind.CloseParenthesis,
            ',' => XylTokenKind.Comma,
            '>' => Consume('=') ? XylTokenKind.GreaterEqual : XylTokenKind.Greater,
            '<' => Consume('=') ? XylTokenKind.LessEqual : XylTokenKind.Less,
            '=' when Consume('=') => XylTokenKind.Equal,
            '!' => Consume('=') ? XylTokenKind.NotEqual : XylTokenKind.Not,
            '&' when Consume('&') => XylTokenKind.And,
            '|' when Consume('|') => XylTokenKind.Or,
            _ => throw new XylException($"无法识别字符：{symbol}", start)
        };
        return new XylToken(kind, source[start.._position], start);
    }
}