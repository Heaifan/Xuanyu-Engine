namespace XuanYu.Core.Xyl;

public static class XylExperimentStatistics
{
    public static XylExperimentStatisticsResult Calculate(XylExperimentResult result,
        bool splitByCombination = false)
    {
        ArgumentNullException.ThrowIfNull(result);
        var groups = result.Samples.GroupBy(sample => (
            sample.CaseIndex, sample.ObjectId, sample.ModelId,
            CombinationIndex: splitByCombination ? (int?)sample.CombinationIndex : null));
        var summaries = groups.Select(group => Summarize(group.Key.CaseIndex,
            group.Key.ObjectId, group.Key.ModelId, group.Key.CombinationIndex, group)).ToArray();
        return new(result.Seed, result.PlannedRuns, result.Cancelled, Array.AsReadOnly(summaries));
    }

    private static XylExperimentGroupStatistics Summarize(int caseIndex, Guid? objectId,
        Guid modelId, int? combinationIndex, IEnumerable<XylExperimentSample> samples)
    {
        var completed = samples.ToArray();
        var numeric = new List<XylExperimentNumericSummary>();
        var boolean = new List<XylExperimentBooleanSummary>();
        var outputs = completed.Where(sample => sample.Succeeded)
            .SelectMany(sample => sample.Outputs!)
            .GroupBy(output => output.Key, StringComparer.Ordinal);
        foreach (var output in outputs)
        {
            if (output.First().Value.IsBoolean)
            {
                int trueCount = output.Count(value => value.Value.AsBoolean());
                boolean.Add(new(output.Key, trueCount, output.Count() - trueCount));
            }
            else
            {
                numeric.Add(XylExperimentNumericStatistics.Calculate(output.Key,
                    output.Select(value => value.Value.AsNumber()).ToArray()));
            }
        }
        return new(caseIndex, objectId, modelId, combinationIndex, completed.Length,
            completed.Count(sample => !sample.Succeeded), numeric.AsReadOnly(), boolean.AsReadOnly());
    }
}