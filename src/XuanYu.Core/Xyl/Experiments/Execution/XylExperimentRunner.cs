using System.Collections.ObjectModel;

namespace XuanYu.Core.Xyl;

public static class XylExperimentRunner
{
    public static XylExperimentResult Run(XylExperimentPlan plan,
        CancellationToken cancellationToken = default, Action<XylExperimentProgress>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var random = new Random(plan.Seed);
        var samples = new List<XylExperimentSample>();
        progress?.Invoke(new(0, plan.PlannedRuns));
        foreach (var item in plan.Cases)
        {
            var preview = item.Preview;
            for (int run = 0; run < preview.PlannedRuns; run++)
            {
                if (cancellationToken.IsCancellationRequested)
                    return new(plan.Seed, plan.PlannedRuns, true, samples.AsReadOnly());
                int combination = run / preview.Repetitions;
                int repeat = run % preview.Repetitions;
                samples.Add(Evaluate(item, combination, repeat, random));
                progress?.Invoke(new(samples.Count, plan.PlannedRuns));
            }
        }
        return new(plan.Seed, plan.PlannedRuns, false, samples.AsReadOnly());
    }

    private static XylExperimentSample Evaluate(XylExperimentPlannedCase item,
        int combination, int repeat, Random random)
    {
        var preview = item.Preview;
        var inputs = ReadInputs(item.Axes, combination, random);
        try
        {
            var outputs = new ReadOnlyDictionary<string, XylValue>(
                new Dictionary<string, XylValue>(item.Model.Evaluate(inputs), StringComparer.Ordinal));
            return new(preview.CaseIndex, preview.ObjectId, preview.ModelId,
                combination, repeat, inputs, outputs, null);
        }
        catch (XylModelException error)
        {
            return new(preview.CaseIndex, preview.ObjectId, preview.ModelId,
                combination, repeat, inputs, null, error.Message);
        }
    }

    private static IReadOnlyDictionary<string, XylValue> ReadInputs(XylExperimentAxis[] axes,
        int combination, Random random)
    {
        var values = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        // 最后一个扫描轴变化最快；按模型参数顺序取样，保证同一计划的随机序列可复现。
        var indices = new int[axes.Length];
        for (int i = axes.Length - 1; i >= 0; i--)
        {
            indices[i] = combination % axes[i].Count;
            combination /= axes[i].Count;
        }
        for (int i = 0; i < axes.Length; i++)
            values.Add(axes[i].Name, axes[i].Read(indices[i], random));
        return new ReadOnlyDictionary<string, XylValue>(values);
    }
}