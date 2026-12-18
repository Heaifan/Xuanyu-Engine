namespace XuanYu.Core.Xyl;

public sealed record XylExperimentScatterPoint(int CaseIndex, Guid? ObjectId, int SampleIndex, double X, double Y);
public sealed record XylExperimentHistogramBin(double Lower, double Upper, int Count);

public static class XylExperimentDistribution
{
    public static IReadOnlyList<XylExperimentScatterPoint> Scatter(XylExperimentResult result, Guid modelId,
        string input, string output)
    {
        var points = new List<XylExperimentScatterPoint>();
        foreach (var group in result.Samples.Where(s => s.ModelId == modelId).GroupBy(s => s.CaseIndex))
        {
            int index = 0;
            foreach (var sample in group)
            {
                index++;
                if (sample.Succeeded && sample.Inputs.TryGetValue(input, out var x) && !x.IsBoolean &&
                    sample.Outputs!.TryGetValue(output, out var y) && !y.IsBoolean)
                    points.Add(new(sample.CaseIndex, sample.ObjectId, index, x.AsNumber(), y.AsNumber()));
            }
        }
        return points.AsReadOnly();
    }

    public static IReadOnlyList<double> BinEdges(IEnumerable<double> values, int bins)
    {
        if (bins < 1 || bins > 100) throw new ArgumentOutOfRangeException(nameof(bins));
        var data = values.ToArray();
        if (data.Length == 0) return [];
        double min = data.Min(), max = data.Max();
        if (min == max) { double pad = Math.Max(0.5, Math.Abs(min) * 0.05); return [min - pad, max + pad]; }
        return Array.AsReadOnly(Enumerable.Range(0, bins + 1)
            .Select(i => i == bins ? max : min + (max - min) * ((double)i / bins)).ToArray());
    }

    public static IReadOnlyList<XylExperimentHistogramBin> Histogram(IEnumerable<double> values, IReadOnlyList<double> edges)
    {
        if (edges.Count < 2) return [];
        var counts = new int[edges.Count - 1];
        var boundaries = edges.ToArray();
        foreach (double value in values)
        {
            if (value < boundaries[0] || value > boundaries[^1]) continue;
            int index = Array.BinarySearch(boundaries, value);
            if (index < 0) index = ~index - 1;
            counts[Math.Min(index, counts.Length - 1)]++;
        }
        return Array.AsReadOnly(counts.Select((count, i) => new XylExperimentHistogramBin(
            boundaries[i], boundaries[i + 1], count)).ToArray());
    }
}