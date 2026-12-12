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

    internal static Expression BuildLocalOutput(string source, Func<string, int, Expression> read)
    {
        bool onlyLocals = true, usedLocal = false;
        var value = XylExpressionCompiler.Build(XylExpression.Parse(source), (name, position) =>
        {
            var item = read(name, position);
            if (item is MethodCallExpression call && call.Method.DeclaringType == typeof(XylValue) &&
                call.Method.Name == nameof(XylValue.FromNumber) && call.Arguments[0] is ParameterExpression)
                usedLocal = true;
            else
                onlyLocals = false;
            return item;
        });
        return onlyLocals && usedLocal ? LowerLocalOutput(value) : value;
    }

    private static Expression LowerLocalOutput(Expression value)
    {
        if (value is not MethodCallExpression boxed || boxed.Method.DeclaringType != typeof(XylValue) ||
            boxed.Method.Name != "NumberAt") return value;
        // 保留原输出包装及位置；除法只降级分子，除数零值检查留在原位置。
        if (boxed.Arguments[0] is BinaryExpression { NodeType: ExpressionType.Divide } divide)
            return boxed.Update(null, [divide.Update(Unbox(divide.Left), divide.Conversion, divide.Right),
                boxed.Arguments[1]]);
        return KnownNumber(value) is MethodCallExpression guard
            ? boxed.Update(null, [guard.Arguments[0], boxed.Arguments[1]])
            : value;
    }

    private static Expression Unbox(Expression value) => value is MethodCallExpression
        { Method.Name: "RequireNumber", Object: { } boxed } ? KnownNumber(boxed) ?? value : value;
}