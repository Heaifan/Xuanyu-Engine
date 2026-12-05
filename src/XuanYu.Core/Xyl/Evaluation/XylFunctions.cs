namespace XuanYu.Core.Xyl;

internal static class XylFunctions
{
    public static XylValue Evaluate(XylCall call, XylEvaluator evaluator)
    {
        int count = Arity(call);
        RequireArity(call, count);
        double a = evaluator.Evaluate(call.Arguments[0]).RequireNumber(call.Position);
        double b = count >= 2 ? evaluator.Evaluate(call.Arguments[1]).RequireNumber(call.Position) : 0;
        double c = count == 3 ? evaluator.Evaluate(call.Arguments[2]).RequireNumber(call.Position) : 0;
        double result = Calculate(call, a, b, c);
        return XylValue.NumberAt(result, call.Position);
    }

    internal static void RequireArity(XylCall call, int count)
    {
        if (call.Arguments.Count != count)
            throw new XylException($"函数 {call.Name} 需要 {count} 个参数。", call.Position);
    }

    private static int Arity(XylCall call) => call.Name switch
    {
        "abs" or "floor" or "ceil" or "round" or "sqrt" or "exp" or "ln" or "log10" or
        "sin" or "cos" or "tan" or "asin" or "acos" or "atan" or "degrees" or "radians" => 1,
        "min" or "max" or "pow" or "atan2" => 2,
        "clamp" or "lerp" => 3,
        _ => throw new XylException($"未知函数：{call.Name}", call.Position)
    };

    private static double Calculate(XylCall call, double a, double b, double c) => call.Name switch
    {
        "abs" => Math.Abs(a),
        "min" => Math.Min(a, b),
        "max" => Math.Max(a, b),
        "clamp" => b <= c ? Math.Clamp(a, b, c)
            : throw new XylException("clamp 的下限不能大于上限。", call.Position),
        "floor" => Math.Floor(a),
        "ceil" => Math.Ceiling(a),
        "round" => Math.Round(a, MidpointRounding.ToEven),
        "pow" => Math.Pow(a, b),
        "sqrt" => Math.Sqrt(a),
        "exp" => Math.Exp(a),
        "ln" => Math.Log(a),
        "log10" => Math.Log10(a),
        "sin" => Math.Sin(a),
        "cos" => Math.Cos(a),
        "tan" => Math.Tan(a),
        "asin" => Math.Asin(a),
        "acos" => Math.Acos(a),
        "atan" => Math.Atan(a),
        "atan2" => Math.Atan2(a, b),
        "degrees" => a * (180d / Math.PI),
        "radians" => a * (Math.PI / 180d),
        "lerp" => a * (1d - c) + b * c,
        _ => throw new InvalidOperationException("未知 XYL 数学函数。")
    };
}