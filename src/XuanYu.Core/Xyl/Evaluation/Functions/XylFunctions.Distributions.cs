namespace XuanYu.Core.Xyl;

internal static partial class XylFunctions
{
    private static double Exponential(double x, double rate, bool cumulative, int position)
    {
        if (rate <= 0) throw new XylException("指数分布的速率必须大于零。", position);
        if (x < 0) return 0;
        double z = rate * x;
        return cumulative ? -double.ExpM1(-z) : rate * Math.Exp(-z);
    }

    private static double Uniform(double x, double lower, double upper, bool cumulative, int position)
    {
        if (upper <= lower) throw new XylException("均匀分布的上限必须大于下限。", position);
        if (x < lower) return 0;
        if (x > upper) return cumulative ? 1 : 0;
        return cumulative ? (x - lower) / (upper - lower) : 1 / (upper - lower);
    }
}
