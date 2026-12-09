namespace XuanYu.Core.Xyl;

public sealed record XylExperimentPlotSeries(int CaseIndex, Guid? ObjectId, Guid ModelId,
    IReadOnlyList<double?> Values)
{
    public static IReadOnlyList<XylExperimentPlotSeries> Read(XylExperimentResult result,
        Guid modelId, string output)
    {
        ArgumentNullException.ThrowIfNull(result);
        return Array.AsReadOnly(result.Samples.Where(s => s.ModelId == modelId)
            .GroupBy(s => (s.CaseIndex, s.ObjectId, s.ModelId))
            .Select(g => new XylExperimentPlotSeries(g.Key.CaseIndex, g.Key.ObjectId,
                g.Key.ModelId, Array.AsReadOnly(g.Select(s => ReadNumber(s, output)).ToArray())))
            .ToArray());
    }

    private static double? ReadNumber(XylExperimentSample sample, string output) =>
        sample.Succeeded && sample.Outputs!.TryGetValue(output, out var value) && !value.IsBoolean
            ? value.AsNumber() : null;
}