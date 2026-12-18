using System.Linq.Expressions;

namespace XuanYu.Core.Xyl;

public static partial class XylExpressionCompiler
{
    public static Expression Build(XylExpression expression,
        Func<string, int, Expression> readVariable) => BuildNode(expression.Root, readVariable);

    private static Expression BuildNode(XylNode node, Func<string, int, Expression> read) => node switch
    {
        XylLiteral literal => Expression.Constant(literal.Value),
        XylVariable variable => read(variable.Name, variable.Position),
        XylUnary unary => BuildUnary(unary, read),
        XylBinary binary => BuildBinary(binary, read),
        XylCall call => BuildCall(call, read),
        _ => throw new InvalidOperationException("未知 XYL 语法节点。")
    };

    private static Expression BuildUnary(XylUnary node, Func<string, int, Expression> read)
    {
        var operand = BuildNode(node.Operand, read);
        if (node.Operator == XylTokenKind.Not)
            return BooleanValue(Expression.Not(Boolean(operand, node.Position)));
        var number = Number(operand, node.Position);
        return NumberValue(node.Operator == XylTokenKind.Minus ? Expression.Negate(number) : number,
            node.Position);
    }

    private static Expression Number(Expression value, int position) =>
        Expression.Call(value, nameof(XylValue.RequireNumber), null, Expression.Constant(position));

    private static Expression Boolean(Expression value, int position) =>
        Expression.Call(value, nameof(XylValue.RequireBoolean), null, Expression.Constant(position));

    private static Expression NumberValue(Expression number, int position) =>
        Expression.Call(typeof(XylValue), nameof(XylValue.NumberAt), null, number,
            Expression.Constant(position));

    private static Expression BooleanValue(Expression boolean) =>
        Expression.Call(typeof(XylValue), nameof(XylValue.FromBoolean), null, boolean);
}