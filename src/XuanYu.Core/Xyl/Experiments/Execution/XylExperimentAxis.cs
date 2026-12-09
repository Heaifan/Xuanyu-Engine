namespace XuanYu.Core.Xyl;

internal sealed record XylExperimentAxis(string Name, int Count, Func<int, Random, XylValue> Read)
{
    internal static XylExperimentAxis Compile(XylModelParameter parameter, XylExperimentInput source,
        IReadOnlyDictionary<string, XylValue> bound, int maxRuns)
    {
        return source switch
        {
            XylExperimentInput.Default => Constant(parameter, parameter.DefaultValue),
            XylExperimentInput.Fixed value => Constant(parameter, value.Value),
            XylExperimentInput.Bound => Constant(parameter, bound[parameter.Name]),
            XylExperimentInput.Range range => Scan(parameter, range, maxRuns),
            XylExperimentInput.Sequence sequence => Sequence(parameter, sequence, maxRuns),
            XylExperimentInput.Uniform uniform => Uniform(parameter, uniform),
            _ => throw new XylModelException($"无效参数来源：{parameter.Name}")
        };
    }

    private static XylExperimentAxis Constant(XylModelParameter parameter, XylValue value)
    {
        RequireType(parameter, value.IsBoolean);
        return new(parameter.Name, 1, (_, _) => value);
    }

    private static XylExperimentAxis Scan(XylModelParameter parameter, XylExperimentInput.Range range,
        int maxRuns)
    {
        RequireType(parameter, false);
        double intervals = (range.End - range.Start) / range.Step;
        if (!double.IsFinite(range.Start) || !double.IsFinite(range.End) || !double.IsFinite(range.Step)
            || range.Step == 0 || !double.IsFinite(intervals) || intervals < 0)
            throw new XylModelException($"无效扫描范围：{parameter.Name}");
        double count = Math.Floor(Math.BitIncrement(intervals)) + 1;
        if (count > maxRuns) throw new XylModelException($"扫描次数超过运行预算：{parameter.Name}");
        return new(parameter.Name, (int)count, (index, _) =>
        {
            double value = range.Start + index * range.Step;
            return XylValue.FromNumber(range.Step > 0 ? Math.Min(value, range.End) : Math.Max(value, range.End));
        });
    }

    private static XylExperimentAxis Sequence(XylModelParameter parameter, XylExperimentInput.Sequence source,
        int maxRuns)
    {
        ArgumentNullException.ThrowIfNull(source.Values);
        if (source.Values.Count == 0 || source.Values.Count > maxRuns)
            throw new XylModelException($"序列为空或超过运行预算：{parameter.Name}");
        var values = source.Values.ToArray();
        foreach (var value in values) RequireType(parameter, value.IsBoolean);
        return new(parameter.Name, values.Length, (index, _) => values[index]);
    }

    private static XylExperimentAxis Uniform(XylModelParameter parameter, XylExperimentInput.Uniform source)
    {
        RequireType(parameter, false);
        double span = source.Maximum - source.Minimum;
        if (!double.IsFinite(source.Minimum) || !double.IsFinite(source.Maximum)
            || !double.IsFinite(span) || span < 0)
            throw new XylModelException($"无效均匀分布范围：{parameter.Name}");
        return new(parameter.Name, 1, (_, random) =>
            XylValue.FromNumber(source.Minimum + random.NextDouble() * span));
    }

    private static void RequireType(XylModelParameter parameter, bool isBoolean)
    {
        if (parameter.DefaultValue.IsBoolean != isBoolean)
            throw new XylModelException($"实验参数类型不匹配：{parameter.Name}");
    }
}