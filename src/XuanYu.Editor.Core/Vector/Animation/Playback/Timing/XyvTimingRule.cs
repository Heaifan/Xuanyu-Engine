using System.Text.RegularExpressions;

namespace XuanYu.Editor.Xyv;

internal sealed record XyvTimingRule(double[] Clocks, (string Id, double Offset)[] Ends)
{
    private static readonly Regex End = new(@"^([A-Za-z_][\w.:-]*)\.end(?:\s*\+\s*(.+))?$", RegexOptions.CultureInvariant);
    internal static XyvTimingRule Read(string begin)
    {
        List<double> clocks = []; List<(string, double)> ends = [];
        foreach (string term in begin.Split(';', StringSplitOptions.TrimEntries))
        {
            if (XyvSvgAnimationReader.Seconds(term) is { } clock) { clocks.Add(clock); continue; }
            var match = End.Match(term);
            if (!match.Success || (match.Groups[2].Success && XyvSvgAnimationReader.Seconds(match.Groups[2].Value) is null))
                throw new InvalidDataException($"暂不支持 begin 条件：{term}。");
            ends.Add((match.Groups[1].Value, match.Groups[2].Success ? XyvSvgAnimationReader.Seconds(match.Groups[2].Value)!.Value : 0));
        }
        return new(clocks.Distinct().Order().ToArray(), ends.Distinct().ToArray());
    }
}