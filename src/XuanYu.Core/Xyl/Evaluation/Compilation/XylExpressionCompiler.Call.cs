using System.Linq.Expressions;

namespace XuanYu.Core.Xyl;

public static partial class XylExpressionCompiler
{
    private static Expression BuildCall(XylCall call, Func<string, int, Expression> read)
    {
        int count;
        try
        {
            count = XylFormulaCatalog.Arity(call);
            XylFunctions.RequireArity(call, count);
        }
        catch (XylException error)
        {
            // 解释器只在实际执行到该调用时报告函数错误。
            return BuildError(error);
        }
        if (call.Name == "if")
            return Expression.Condition(Boolean(BuildNode(call.Arguments[0], read), call.Position),
                BuildNode(call.Arguments[1], read), BuildNode(call.Arguments[2], read));
        var a = Number(BuildNode(call.Arguments[0], read), call.Position);
        var b = count >= 2 ? Number(BuildNode(call.Arguments[1], read), call.Position) : Expression.Constant(0d);
        var c = count == 3 ? Number(BuildNode(call.Arguments[2], read), call.Position) : Expression.Constant(0d);
        var result = Expression.Call(typeof(XylFunctions), nameof(XylFunctions.Calculate), null,
            Expression.Constant(call), a, b, c);
        return NumberValue(result, call.Position);
    }

    private static Expression BuildError(XylException error) => Expression.Throw(
        Expression.New(typeof(XylException).GetConstructor([typeof(string), typeof(int)])!,
            Expression.Constant(error.Message), Expression.Constant(error.Position)), typeof(XylValue));
}