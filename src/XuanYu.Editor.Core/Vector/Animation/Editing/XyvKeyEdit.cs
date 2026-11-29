using System.Globalization;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

internal sealed class XyvKeyEdit
{
    private readonly XElement node;
    private readonly XyvTrack track;
    private readonly List<double> _times;
    private readonly List<string> _values;
    internal XyvKeyEdit(XElement node, XyvTrack track)
    {
        this.node = node; this.track = track; _times = [.. track.Times];
        _values = node.Name.LocalName == "set" ? [node.Attribute("to")!.Value] :
            node.Attribute("values") is { } raw ? raw.Value.Split(';', StringSplitOptions.TrimEntries).ToList() :
            [node.Attribute("from")!.Value, node.Attribute("to")!.Value];
    }
    private bool IsSet => node.Name.LocalName == "set";
    private double Normalize(double time) => (time - track.Begin) / track.Duration;
    private double Limit => Math.Min(1, track.Repeat);

    internal void Move(IReadOnlyList<int> keys, double seconds)
    {
        foreach (int k in keys.Distinct())
        {
            CheckMovable(k);
            _times[k] += seconds / track.Duration;
            if (_times[k] <= 0 || _times[k] > Limit) throw new InvalidDataException("关键帧超出可编辑周期。");
        }
        if (_times.Zip(_times.Skip(1)).Any(p => p.First >= p.Second))
            throw new InvalidDataException("关键帧不能重叠或跨越相邻关键帧。");
    }
    internal void Delete(IReadOnlyList<int> keys)
    {
        RequireStructure();
        foreach (int k in keys.Distinct().OrderDescending())
        { CheckMovable(k); _times.RemoveAt(k); _values.RemoveAt(k); }
        if (_times.Count < 2) throw new InvalidDataException("动画至少需要两个关键值。");
    }
    internal void SetValue(int key, string value) => _values[key] = Raw(track, value);
    internal void Insert(double time)
    {
        RequireStructure();
        if (Normalize(time) <= 0 || Normalize(time) >= 1 || Normalize(time) >= Limit)
            throw new InvalidDataException("请在首个动画周期的有效内部位置插帧。");
        Paste([time], [track.Sample(time) ?? throw new InvalidDataException("当前时刻无有效动画值。")]);
    }
    internal void Paste(IReadOnlyList<double> times, IReadOnlyList<string> values)
    {
        RequireStructure();
        if (times.Count != values.Count || times.Count == 0) throw new InvalidDataException("无有效关键帧可粘贴。");
        for (int i = 0; i < times.Count; i++)
        {
            double t = Normalize(times[i]);
            if (!double.IsFinite(t) || t <= 0 || t >= 1 || t >= Limit)
                throw new InvalidDataException("插帧位置必须位于首个动画周期有效内部。");
            if (_times.Any(x => Math.Abs(x - t) < 1e-9)) throw new InvalidDataException("目标时刻已有关键帧。");
            int k = _times.FindIndex(x => x > t); if (k < 0) k = _times.Count;
            _times.Insert(k, t); _values.Insert(k, Raw(track, values[i]));
        }
    }
    internal void Write()
    {
        if (IsSet) { node.SetAttributeValue("to", _values[0]); return; }
        node.SetAttributeValue("from", null); node.SetAttributeValue("to", null);
        node.SetAttributeValue("values", string.Join(";", _values));
        node.SetAttributeValue("keyTimes", string.Join(";", _times.Select(t => t.ToString("G17", CultureInfo.InvariantCulture))));
    }
    private void CheckMovable(int key)
    {
        if (IsSet || key == 0 || (track.Mode != "discrete" && key == _times.Count - 1))
            throw new InvalidDataException("该端点由 SVG 时序约束固定；可修改其数值。");
    }
    private void RequireStructure()
    {
        if (IsSet || track.Mode == "spline") throw new InvalidDataException("set 或贝塞尔通道暂不支持增删关键帧；可编辑既有关键值。");
    }
    private static string Raw(XyvTrack track, string value)
    {
        string text = value.Trim();
        if (track.Transform is { } kind && text.StartsWith(kind + "(", StringComparison.Ordinal) && text.EndsWith(')'))
            return text[(kind.Length + 1)..^1];
        return text;
    }
}