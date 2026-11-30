namespace XuanYu.Editor.Xyv;

internal static class XyvTimingResolve
{
    internal static XyvTimingPlan Compile(Dictionary<int, XyvTrack> tracks,
        Dictionary<int, XyvTimingRule> rules, IReadOnlyList<XyvAnimationInfo> infos, List<string> errors)
    {
        var ids = infos.Select((info, i) => (Id: info.Attributes.GetValueOrDefault("id"), Index: i))
            .Where(x => !string.IsNullOrEmpty(x.Id)).GroupBy(x => x.Id!, StringComparer.Ordinal)
            .Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.Single().Index, StringComparer.Ordinal);
        void Reject(int index, string message)
        {
            tracks.Remove(index); rules.Remove(index);
            errors.Add($"轨道 {index + 1} · {infos[index].Kind}/{infos[index].AttributeName}：{message}");
        }
        while (true)
        {
            var invalid = rules.Where(p => p.Value.Ends.Any(e => !ids.TryGetValue(e.Id, out int source) ||
                !tracks.TryGetValue(source, out var t) || double.IsPositiveInfinity(t.Repeat))).Select(p => p.Key).ToArray();
            foreach (int i in invalid) Reject(i, "结束事件依赖缺失、不可求值或没有有限结束时间。");
            if (invalid.Length > 0) continue;
            var first = First(tracks, rules, ids);
            var unreachable = first.Where(p => !double.IsFinite(p.Value) || !double.IsFinite(p.Value + Length(tracks[p.Key])))
                .Select(p => p.Key).ToArray();
            if (unreachable.Length > 0)
            {
                foreach (int i in unreachable) Reject(i, "时序没有可达的数值种子或时间溢出。");
                continue;
            }
            foreach (var p in first) tracks[p.Key] = tracks[p.Key] with { Begin = p.Value };
            return new XyvTimingPlan(tracks, rules, ids);
        }
    }
    private static Dictionary<int, double> First(Dictionary<int, XyvTrack> tracks,
        Dictionary<int, XyvTimingRule> rules, Dictionary<string, int> ids)
    {
        var first = rules.ToDictionary(p => p.Key, p => p.Value.Clocks.FirstOrDefault(double.PositiveInfinity));
        // 正持续时间的边不会让环路降低最早到达时间；带种子的环可以正常传播。
        for (int round = 0; round < rules.Count; round++)
        {
            bool changed = false;
            foreach (var p in rules)
                foreach (var e in p.Value.Ends)
                {
                    int from = ids[e.Id]; double start = first[from] + Length(tracks[from]) + e.Offset;
                    if (start >= first[p.Key]) continue;
                    first[p.Key] = start; changed = true;
                }
            if (!changed) break;
        }
        return first;
    }
    internal static double Length(XyvTrack track) => track.Duration * (double.IsPositiveInfinity(track.Repeat) ? 1 : track.Repeat);
}