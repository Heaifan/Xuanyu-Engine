namespace XuanYu.Editor.Xyv;

internal sealed class XyvTimingPlan
{
    private readonly Dictionary<int, XyvTrack> _tracks;
    private readonly Dictionary<int, XyvTimingRule> _rules;
    private readonly Dictionary<int, (int Target, double Offset)[]> _followers;
    private readonly HashSet<int> _dynamic;
    internal bool HasCycle { get; }
    internal double Duration { get; }
    internal XyvTimingPlan(Dictionary<int, XyvTrack> tracks, Dictionary<int, XyvTimingRule> rules, Dictionary<string, int> ids)
    {
        _tracks = tracks; _rules = rules;
        _followers = rules.SelectMany(p => p.Value.Ends.Select(e => (Source: ids[e.Id], Target: p.Key, e.Offset)))
            .GroupBy(e => e.Source).ToDictionary(g => g.Key, g => g.Select(e => (e.Target, e.Offset)).ToArray());
        _dynamic = rules.Where(p => p.Value.Ends.Length > 0 || p.Value.Clocks.Length != 1).Select(p => p.Key)
            .Concat(_followers.Keys).ToHashSet();
        HasCycle = DetectCycle();
        Dictionary<int, double> first = [];
        var last = Schedule(double.PositiveInfinity, first, HasCycle);
        if (first.Count != _dynamic.Count) throw new InvalidDataException("存在无法实际触发的事件轨道。");
        foreach (var p in first) tracks[p.Key] = tracks[p.Key] with { Begin = p.Value };
        Duration = tracks.Count == 0 ? 0 : tracks.Max(p => Math.Max(p.Value.Begin,
            rules[p.Key].Clocks.LastOrDefault()) + XyvTimingResolve.Length(p.Value));
        // 无环事件链包括最后实际激活区间；循环预览采用首次激活窗口。
        if (!HasCycle)
            foreach (var p in last) Duration = Math.Max(Duration, p.Value + XyvTimingResolve.Length(tracks[p.Key]));
    }
    private bool DetectCycle()
    {
        var remaining = _dynamic.ToHashSet();
        while (remaining.Count > 0)
        {
            var leaves = remaining.Where(i => !_followers.TryGetValue(i, out var edges) || edges.All(e => !remaining.Contains(e.Target))).ToArray();
            if (leaves.Length == 0) return true;
            remaining.ExceptWith(leaves);
        }
        return false;
    }
    internal Dictionary<int, double> At(double seconds) => Schedule(seconds);
    internal double? Start(int source, Dictionary<int, double> starts) => _dynamic.Contains(source)
        ? starts.TryGetValue(source, out double start) ? start : null : _tracks[source].Begin;

    private Dictionary<int, double> Schedule(double until, Dictionary<int, double>? first = null, bool stopAtFirst = false)
    {
        Dictionary<int, double> starts = [];
        var queue = new PriorityQueue<(int Source, double Begin, bool End), (double Time, int Kind, int Source)>();
        void Enqueue(int source, double begin, bool end, double time)
        {
            if (double.IsFinite(time) && time <= until) queue.Enqueue((source, begin, end), (time, end ? 0 : 1, source));
        }
        foreach (int i in _dynamic)
            foreach (double time in _rules[i].Clocks) Enqueue(i, time, false, time);
        int steps = 0;
        while (queue.TryDequeue(out var item, out var priority))
        {
            if (++steps > 100_000) throw new InvalidDataException("单次时间定位超过十万次事件；请缩短时长或延长循环周期。");
            int source = item.Source; double time = priority.Time;
            if (item.End)
            {
                if (!starts.TryGetValue(source, out double current) || current != item.Begin) continue;
                foreach (var edge in _followers[source]) Enqueue(edge.Target, time + edge.Offset, false, time + edge.Offset);
                continue;
            }
            if (starts.TryGetValue(source, out double previous) && previous == time) continue;
            starts[source] = time; first?.TryAdd(source, time);
            if (stopAtFirst && first!.Count == _dynamic.Count) break;
            if (_followers.ContainsKey(source))
            {
                double end = time + XyvTimingResolve.Length(_tracks[source]);
                if (end <= time) throw new InvalidDataException("事件持续时间低于当前时间精度。");
                Enqueue(source, time, true, end);
            }
        }
        return starts;
    }
}