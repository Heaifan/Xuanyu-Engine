using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public static class XyrCompiledExpression
{
    public static Func<XyrVariableSlots, XylValue> Compile(XylExpression expression,
        XyrVariableSlotLayout layout)
    {
        var slots = Expression.Parameter(typeof(XyrVariableSlots), "slots");
        var body = XylExpressionCompiler.Build(expression, (name, position) =>
            Expression.Call(slots, nameof(XyrVariableSlots.Read), null,
                Expression.Constant(layout.IndexOf(name)), Expression.Constant(position)));
        return Expression.Lambda<Func<XyrVariableSlots, XylValue>>(body, slots).Compile();
    }

    // 只降级已知数值的表达式树；XYL 不认识的形状和动态类型使用原路径。
    internal static Expression? KnownNumber(Expression value)
    {
        if (value is ConstantExpression { Value: XylValue literal } && !literal.IsBoolean)
            return Expression.Constant(literal.AsNumber());
        if (value is not MethodCallExpression boxed || boxed.Method.DeclaringType != typeof(XylValue))
            return null;
        if (boxed.Method.Name == nameof(XylValue.FromNumber) && boxed.Arguments[0] is ParameterExpression local)
            return local;
        if (boxed.Method.Name != "NumberAt") return null;
        var operand = boxed.Arguments[0];
        if (operand is BinaryExpression binary && binary.NodeType is
            ExpressionType.Add or ExpressionType.Subtract or ExpressionType.Multiply)
            operand = binary.Update(Unbox(binary.Left), binary.Conversion, Unbox(binary.Right));
        else if (operand is UnaryExpression { NodeType: ExpressionType.Negate } minus)
            operand = minus.Update(Unbox(minus.Operand));
        else
            return null;
        return Expression.Call(typeof(XylValue), "RequireFiniteNumber", null, operand, boxed.Arguments[1]);
    }

    private static Expression Unbox(Expression value) => value is MethodCallExpression
        { Method.Name: "RequireNumber", Object: { } boxed } ? KnownNumber(boxed) ?? value : value;
}