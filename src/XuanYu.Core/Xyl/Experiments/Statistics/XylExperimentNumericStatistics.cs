namespace XuanYu.Core.Xyl;

internal static class XylExperimentNumericStatistics
{
    internal static XylExperimentNumericSummary Calculate(string name, double[] values)
    {
        Array.Sort(values);
        double mean = values.Average();
        double variance = values.Average(value => (value - mean) * (value - mean));
        return new(name, values.Length, values[0], values[^1], mean,
            Quantile(values, 0.5), Quantile(values, 0.25), Quantile(values, 0.75),
            Math.Sqrt(variance));
    }

    private static double Quantile(double[] sorted, double probability)
    {
        double position = (sorted.Length - 1) * probability;
        int lower = (int)Math.Floor(position);
        int upper = (int)Math.Ceiling(position);
        return sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower);
    }
}