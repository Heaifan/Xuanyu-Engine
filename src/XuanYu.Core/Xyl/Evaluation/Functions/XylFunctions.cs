namespace XuanYu.Core.Xyl;
internal static partial class XylFunctions
{
    public static XylValue Evaluate(XylCall call, XylEvaluator evaluator)
    {
        int count = XylFormulaCatalog.Arity(call);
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
    internal static double Calculate(XylCall call, double a, double b, double c) => call.Name switch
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
        "sign" => Math.Sign(a),
        "trunc" => Math.Truncate(a),
        "frac" => a - Math.Floor(a),
        "mod" => Mod(a, b, call.Position),
        "log2" => Math.Log2(a),
        "log" => a > 0 && b > 0 && b != 1 ? Math.Log(a, b) : throw new XylException("log 的真数和底数必须为正，且底数不能为 1。", call.Position),
        "cbrt" => Math.Cbrt(a),
        "sinh" => Math.Sinh(a),
        "cosh" => Math.Cosh(a),
        "tanh" => Math.Tanh(a),
        "inverseLerp" => a != b ? (c - a) / (b - a) : throw new XylException("插值区间不能为零。", call.Position),
        "saturate" => Math.Clamp(a, 0, 1),
        "smoothstep" => Smooth(a, false),
        "smootherstep" => Smooth(a, true),
        "repeat" => Mod(a, b, call.Position),
        "pingpong" => PingPong(a, b, call.Position),
        "wrap" => b < c ? b + Mod(a - b, c - b, call.Position) : throw new XylException("wrap 的上限必须大于下限。", call.Position),
        "sigmoid" => 1 / (1 + Math.Exp(-a)),
        "step" => b < a ? 0 : 1,
        "exponentialPdf" => Exponential(a, b, false, call.Position),
        "exponentialCdf" => Exponential(a, b, true, call.Position),
        "uniformPdf" => Uniform(a, b, c, false, call.Position),
        "uniformCdf" => Uniform(a, b, c, true, call.Position),
        "factorial" => Factorial(a, call.Position),
        "permutation" => Combinatorial(a, b, false, call.Position),
        "combination" => Combinatorial(a, b, true, call.Position),
        "normalPdf" => Normal(a, b, c, 0, call.Position),
        "normalCdf" => Normal(a, b, c, 1, call.Position),
        "normalSf" => Normal(a, b, c, 2, call.Position),
        "normalQuantile" => Normal(a, b, c, 3, call.Position),
        "binomialPmf" => Binomial(a, b, c, false, call.Position),
        "binomialCdf" => Binomial(a, b, c, true, call.Position),
        "poissonPmf" => Poisson(a, b, false, call.Position),
        "poissonCdf" => Poisson(a, b, true, call.Position),
        _ => throw new InvalidOperationException("未知 XYL 数学函数。")
    };
    private static double Mod(double x, double m, int position)
    {
        if (m <= 0) throw new XylException("mod 的模数必须大于零。", position);
        double remainder = x % m;
        return remainder < 0 ? remainder + m : remainder;
    }
    private static double Smooth(double x, bool quintic)
    {
        x = Math.Clamp(x, 0, 1);
        return quintic ? x * x * x * (x * (6 * x - 15) + 10) : x * x * (3 - 2 * x);
    }
    private static double PingPong(double x, double length, int position)
    {
        if (length <= 0) throw new XylException("周期长度必须大于零。", position);
        double t = Mod(x, 2 * length, position);
        return t <= length ? t : 2 * length - t;
    }
}