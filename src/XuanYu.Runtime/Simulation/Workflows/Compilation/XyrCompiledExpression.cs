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
}