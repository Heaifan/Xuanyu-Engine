using System.Globalization;

namespace XuanYu.Core.Xyl;

internal sealed partial class XylParser
{
    private XylNode ParsePrefix()
    {
        XylToken token = _current;
        switch (token.Kind)
        {
            case XylTokenKind.Number:
                XylNode number = ParseNumber(token);
                Take();
                return number;
            case XylTokenKind.Name:
                Take();
                return _current.Kind == XylTokenKind.OpenParenthesis
                    ? ParseCall(token) : ParseName(token);
            case XylTokenKind.Plus:
            case XylTokenKind.Minus:
            case XylTokenKind.Not:
                Take();
                return new XylUnary(token.Kind, ParseExpression(30), token.Position);
            case XylTokenKind.OpenParenthesis:
                Take();
                XylNode inner = ParseExpression(0);
                if (_current.Kind != XylTokenKind.CloseParenthesis)
                    throw new XylException("缺少右括号。", _current.Position);
                Take();
                return inner;
            default:
                throw new XylException("需要数值、变量或子表达式。", token.Position);
        }
    }

    private static XylNode ParseNumber(XylToken token)
    {
        if (!double.TryParse(token.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            throw new XylException($"非法数字：{token.Text}", token.Position);
        return new XylLiteral(XylValue.NumberAt(value, token.Position), token.Position);
    }

    private static XylNode ParseName(XylToken token) => token.Text switch
    {
        "pi" or "π" => new XylLiteral(XylValue.FromNumber(Math.PI), token.Position),
        "e" => new XylLiteral(XylValue.FromNumber(Math.E), token.Position),
        "true" => new XylLiteral(XylValue.FromBoolean(true), token.Position),
        "false" => new XylLiteral(XylValue.FromBoolean(false), token.Position),
        _ => new XylVariable(token.Text, token.Position)
    };

    private XylNode ParseCall(XylToken name)
    {
        Take();
        var arguments = new List<XylNode>();
        if (_current.Kind != XylTokenKind.CloseParenthesis)
        {
            while (true)
            {
                arguments.Add(ParseExpression(0));
                if (_current.Kind != XylTokenKind.Comma) break;
                Take();
            }
        }
        if (_current.Kind != XylTokenKind.CloseParenthesis)
            throw new XylException("函数调用缺少右括号。", _current.Position);
        Take();
        return new XylCall(name.Text, arguments.AsReadOnly(), name.Position);
    }
}