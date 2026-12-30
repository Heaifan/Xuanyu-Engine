namespace XuanYu.Core.Xyl;

internal static partial class XylFunctions
{
    private static double Factorial(double n, int position)
    {
        RequireCount(n, position);
        if (n > 170) throw new XylException("阶乘超出数值范围。", position);
        double result = 1;
        for (int i = 2; i <= n; i++) result *= i;
        return result;
    }

    private static double Combinatorial(double n, double k, bool combination, int position)
    {
        RequireCount(n, position);
        RequireCount(k, position);
        if (k > n) return 0;
        if (combination) k = Math.Min(k, n - k);
        double result = 1;
        for (double i = 1; i <= k; i++)
        {
            double factor = n - k + i;
            result *= combination ? factor / i : factor;
            if (!double.IsFinite(result))
                throw new XylException("排列组合超出数值范围。", position);
        }
        return result <= 9007199254740992d ? Math.Round(result) : result;
    }

    private static void RequireCount(double value, int position)
    {
        if (value < 0 || value != Math.Truncate(value))
            throw new XylException("计数参数必须为非负整数。", position);
    }
}
