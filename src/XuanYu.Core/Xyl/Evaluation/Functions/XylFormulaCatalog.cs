namespace XuanYu.Core.Xyl;

public sealed record XylFormulaFunction(string Name, string Category, string Signature, string Description, int Arity);

public static class XylFormulaCatalog
{
    public static IReadOnlyList<XylFormulaFunction> Functions { get; } = Array.AsReadOnly<XylFormulaFunction>([
        new("abs", "数值", "abs(x)", "绝对值", 1),
        new("min", "数值", "min(a, b)", "较小值", 2),
        new("max", "数值", "max(a, b)", "较大值", 2),
        new("clamp", "数值", "clamp(x, min, max)", "限制数值范围", 3),
        new("floor", "数值", "floor(x)", "向下取整", 1),
        new("ceil", "数值", "ceil(x)", "向上取整", 1),
        new("round", "数值", "round(x)", "取整，中点取偶数", 1),
        new("lerp", "数值", "lerp(a, b, t)", "线性插值", 3),
        new("pow", "指数对数", "pow(x, n)", "乘方", 2),
        new("sqrt", "指数对数", "sqrt(x)", "平方根", 1),
        new("exp", "指数对数", "exp(x)", "自然指数", 1),
        new("ln", "指数对数", "ln(x)", "自然对数", 1),
        new("log10", "指数对数", "log10(x)", "常用对数", 1),
        new("sin", "三角", "sin(x)", "正弦（弧度）", 1),
        new("cos", "三角", "cos(x)", "余弦（弧度）", 1),
        new("tan", "三角", "tan(x)", "正切（弧度）", 1),
        new("asin", "三角", "asin(x)", "反正弦", 1),
        new("acos", "三角", "acos(x)", "反余弦", 1),
        new("atan", "三角", "atan(x)", "反正切", 1),
        new("atan2", "三角", "atan2(y, x)", "两参数反正切", 2),
        new("degrees", "三角", "degrees(x)", "弧度转角度", 1),
        new("radians", "三角", "radians(x)", "角度转弧度", 1),
        new("sign", "数值", "sign(x)", "符号", 1),
        new("trunc", "数值", "trunc(x)", "向零取整", 1),
        new("frac", "数值", "frac(x)", "非负小数部分", 1),
        new("mod", "数值", "mod(x, m)", "非负数学模", 2),
        new("log2", "指数对数", "log2(x)", "二进制对数", 1),
        new("log", "指数对数", "log(x, b)", "指定底数对数", 2),
        new("cbrt", "指数对数", "cbrt(x)", "立方根", 1),
        new("sinh", "三角", "sinh(x)", "双曲正弦", 1),
        new("cosh", "三角", "cosh(x)", "双曲余弦", 1),
        new("tanh", "三角", "tanh(x)", "双曲正切", 1),
        new("if", "逻辑", "if(condition, a, b)", "仅计算被选中的分支", 3)
    ]);
    private static readonly Dictionary<string, XylFormulaFunction> ByName = Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
    internal static int Arity(XylCall call) => ByName.TryGetValue(call.Name, out var function) ? function.Arity
        : throw new XylException($"未知函数：{call.Name}", call.Position);
}