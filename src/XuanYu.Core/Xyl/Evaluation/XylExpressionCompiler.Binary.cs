using System.Linq.Expressions;

namespace XuanYu.Core.Xyl;

public static partial class XylExpressionCompiler
{
    private static Expression BuildBinary(XylBinary node, Func<string, int, Expression> read)
    {
        var left = BuildNode(node.Left, read);
        var right = BuildNode(node.Right, read);
        int position = node.Position;
        if (node.Operator == XylTokenKind.And)
            return BooleanValue(Expression.AndAlso(Boolean(left, position), Boolean(right, position)));
        if (node.Operator == XylTokenKind.Or)
            return BooleanValue(Expression.OrElse(Boolean(left, position), Boolean(right, position)));
        if (node.Operator is XylTokenKind.Equal or XylTokenKind.NotEqual)
            return Expression.Call(typeof(XylEvaluator), nameof(XylEvaluator.EvaluateEquality), null,
                Expression.Constant(node.Operator), left, right, Expression.Constant(position));
        return BuildNumbers(node.Operator, Number(left, position), Number(right, position), position);
    }

    private static Expression BuildNumbers(XylTokenKind op, Expression a, Expression b, int position)
    {
        var result = op switch
        {
            XylTokenKind.Greater => Expression.GreaterThan(a, b),
            XylTokenKind.GreaterEqual => Expression.GreaterThanOrEqual(a, b),
            XylTokenKind.Less => Expression.LessThan(a, b),
            XylTokenKind.LessEqual => Expression.LessThanOrEqual(a, b),
            XylTokenKind.Plus => Expression.Add(a, b),
            XylTokenKind.Minus => Expression.Subtract(a, b),
            XylTokenKind.Multiply => Expression.Multiply(a, b),
            XylTokenKind.Divide => Expression.Divide(a, NonZero(b, position)),
            XylTokenKind.Remainder => Expression.Modulo(a, NonZero(b, position)),
            XylTokenKind.Power => Expression.Power(a, b),
            _ => throw new InvalidOperationException("未知 XYL 二元运算符。")
        };
        return result.Type == typeof(bool) ? BooleanValue(result) : NumberValue(result, position);
    }

    private static Expression NonZero(Expression value, int position) =>
        Expression.Call(typeof(XylEvaluator), nameof(XylEvaluator.NonZero), null, value,
            Expression.Constant(position));
}