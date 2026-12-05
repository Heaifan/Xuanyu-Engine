namespace XuanYu.Core.Xyl;

internal enum XylTokenKind
{
    End, Number, Name,
    Plus, Minus, Multiply, Divide, Remainder, Power,
    OpenParenthesis, CloseParenthesis, Comma,
    Greater, GreaterEqual, Less, LessEqual, Equal, NotEqual,
    And, Or, Not
}

internal readonly record struct XylToken(XylTokenKind Kind, string Text, int Position);