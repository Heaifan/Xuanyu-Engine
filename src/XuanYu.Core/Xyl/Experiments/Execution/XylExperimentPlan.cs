namespace XuanYu.Core.Xyl;

public sealed record XylExperimentCasePreview(int CaseIndex, Guid? ObjectId, Guid ModelId,
    int ParameterCombinations, int Repetitions, int PlannedRuns);

internal sealed record XylExperimentPlannedCase(XylExperimentCasePreview Preview,
    IXylExecutableModel Model, XylExperimentAxis[] Axes);

public sealed class XylExperimentPlan
{
    internal IReadOnlyList<XylExperimentPlannedCase> Cases { get; }
    public IReadOnlyList<XylExperimentCasePreview> Preview { get; }
    public int PlannedRuns { get; }
    public int Seed { get; }

    private XylExperimentPlan(XylExperimentPlannedCase[] cases, int count, int seed)
    {
        Cases = Array.AsReadOnly(cases);
        Preview = Array.AsReadOnly(cases.Select(c => c.Preview).ToArray());
        PlannedRuns = count;
        Seed = seed;
    }

    public static XylExperimentPlan Create(XylExperimentObjects objects,
        IReadOnlyList<XylExperimentCase> cases, int seed, int maxRuns)
    {
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentNullException.ThrowIfNull(cases);
        if (cases.Count == 0 || maxRuns <= 0 || cases.Count > maxRuns)
            throw new XylModelException("实验组合为空或超过运行预算。");
        var compiled = new XylExperimentPlannedCase[cases.Count];
        int total = 0;
        for (int i = 0; i < cases.Count; i++)
        {
            compiled[i] = CompileCase(objects, cases[i], i, maxRuns - total);
            total += compiled[i].Preview.PlannedRuns;
        }
        return new(compiled, total, seed);
    }

    private static XylExperimentPlannedCase CompileCase(XylExperimentObjects objects,
        XylExperimentCase item, int index, int remaining)
    {
        ValidateCase(objects, item, remaining);
        var bindings = item.Inputs.Where(p => p.Value is XylExperimentInput.Bound).Select(p =>
        {
            var bound = (XylExperimentInput.Bound)p.Value;
            return new XylParameterBinding(p.Key, bound.ObjectId, bound.PropertyId);
        }).ToArray();
        var values = XylExperimentBindings.Resolve(objects, bindings);
        var axes = item.Model.Parameters.Select(parameter => XylExperimentAxis.Compile(parameter,
            item.Inputs.GetValueOrDefault(parameter.Name, new XylExperimentInput.Default()),
            values, remaining / item.Repetitions)).ToArray();
        int combinations = CountCombinations(axes, remaining / item.Repetitions);
        return new(new(index, item.ObjectId, item.ModelId, combinations, item.Repetitions,
            combinations * item.Repetitions), item.Model, axes);
    }

    private static void ValidateCase(XylExperimentObjects objects, XylExperimentCase item, int remaining)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(item.Model);
        ArgumentNullException.ThrowIfNull(item.Inputs);
        if (item.ModelId == Guid.Empty || item.Repetitions <= 0 || item.Repetitions > remaining)
            throw new XylModelException("模型标识无效、重复次数无效或超过运行预算。");
        if (item.ObjectId is Guid id) _ = objects.Get(id);
        var names = item.Model.Parameters.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var input in item.Inputs)
            if (!names.Contains(input.Key) || input.Value is null)
                throw new XylModelException($"未知参数或无效参数来源：{input.Key}");
    }

    private static int CountCombinations(XylExperimentAxis[] axes, int budget)
    {
        int count = 1;
        foreach (var axis in axes)
        {
            if (axis.Count > budget / count) throw new XylModelException("参数组合超过运行预算。");
            count *= axis.Count;
        }
        return count;
    }
}