namespace XuanYu.Core.Xyl;

public sealed record XylExperimentHeatCell(int CaseIndex, Guid? ObjectId, double X, double Y, int Count, double Mean);
public sealed record XylExperimentHeatmap(double[] XValues, double[] YValues, IReadOnlyList<XylExperimentHeatCell> Cells);
public sealed record XylExperimentCorrelation(int CaseIndex, Guid? ObjectId, string Input, int Count, double? Coefficient);

public static class XylExperimentMultivariate
{
    public static XylExperimentHeatmap Heatmap(XylExperimentResult result, Guid modelId,
        string x, string y, string output)
    {
        if (x == y) throw new ArgumentException("热力图需要两个不同的输入参数。");
        var samples = result.Samples.Where(s => s.ModelId == modelId)
            .Select(s => (Sample: s, X: Number(s.Inputs, x), Y: Number(s.Inputs, y)))
            .Where(p => p.X.HasValue && p.Y.HasValue).ToArray();
        var cells = samples.Where(p => p.Sample.Succeeded)
            .Select(p => (p.Sample, p.X, p.Y, Z: Number(p.Sample.Outputs!, output)))
            .Where(p => p.Z.HasValue)
            .GroupBy(p => (p.Sample.CaseIndex, p.Sample.ObjectId, X: p.X!.Value, Y: p.Y!.Value))
            .Select(g => new XylExperimentHeatCell(g.Key.CaseIndex, g.Key.ObjectId, g.Key.X, g.Key.Y,
                g.Count(), g.Average(p => p.Z!.Value))).ToArray();
        return new(samples.Select(p => p.X!.Value).Distinct().Order().ToArray(),
            samples.Select(p => p.Y!.Value).Distinct().Order().ToArray(), cells);
    }

    public static IReadOnlyList<XylExperimentCorrelation> Correlations(XylExperimentResult result,
        Guid modelId, IEnumerable<string> inputs, string output)
    {
        var groups = result.Samples.Where(s => s.ModelId == modelId).GroupBy(s => (s.CaseIndex, s.ObjectId));
        var names = inputs.Distinct(StringComparer.Ordinal).ToArray();
        return groups.SelectMany(g => names.Select(name =>
        {
            var pairs = g.Where(s => s.Succeeded).Select(s => (X: Number(s.Inputs, name), Y: Number(s.Outputs!, output)))
                .Where(p => p.X.HasValue && p.Y.HasValue).Select(p => (p.X!.Value, p.Y!.Value)).ToArray();
            return new XylExperimentCorrelation(g.Key.CaseIndex, g.Key.ObjectId, name, pairs.Length, Pearson(pairs));
        })).ToArray();
    }

    private static double? Number(IReadOnlyDictionary<string, XylValue> values, string name) =>
        values.TryGetValue(name, out var v) && !v.IsBoolean && double.IsFinite(v.AsNumber()) ? v.AsNumber() : null;

    private static double? Pearson((double X, double Y)[] pairs)
    {
        if (pairs.Length < 2) return null;
        double mx = pairs.Average(p => p.X), my = pairs.Average(p => p.Y);
        double xx = 0, yy = 0, xy = 0;
        foreach (var p in pairs)
        { double a = p.X - mx, b = p.Y - my; xx += a * a; yy += b * b; xy += a * b; }
        if (xx == 0 || yy == 0) return null;
        double r = xy / Math.Sqrt(xx) / Math.Sqrt(yy);
        return double.IsFinite(r) ? Math.Clamp(r, -1, 1) : null;
    }
}