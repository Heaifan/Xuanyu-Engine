namespace XuanYu.Core.Xyl;

public sealed record XylCurveSample(double X, double? Y, string? Error);

public static class XylCurveSampler
{
    public static IReadOnlyList<XylCurveSample> Sample(XylExpression expression,
        IReadOnlyDictionary<string, XylValue> variables, string variableName,
        double minimum, double maximum, int sampleCount)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(variables);
        ArgumentException.ThrowIfNullOrWhiteSpace(variableName);
        if (!double.IsFinite(minimum) || !double.IsFinite(maximum) || minimum >= maximum || !double.IsFinite(maximum - minimum))
            throw new ArgumentOutOfRangeException(nameof(minimum), "曲线扫描范围必须是有限且递增的区间。");
        if (sampleCount is < 2 or > 4096)
            throw new ArgumentOutOfRangeException(nameof(sampleCount), "曲线采样数量必须位于 2 到 4096 之间。");

        var values = variables.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        var samples = new XylCurveSample[sampleCount];
        double step = (maximum - minimum) / (sampleCount - 1);
        for (int i = 0; i < sampleCount; i++)
        {
            double x = i == sampleCount - 1 ? maximum : minimum + step * i;
            values[variableName] = XylValue.FromNumber(x);
            try
            {
                samples[i] = new XylCurveSample(x, expression.Evaluate(values).AsNumber(), null);
            }
            catch (XylException error)
            {
                samples[i] = new XylCurveSample(x, null, error.Message);
            }
        }
        return Array.AsReadOnly(samples);
    }
}
