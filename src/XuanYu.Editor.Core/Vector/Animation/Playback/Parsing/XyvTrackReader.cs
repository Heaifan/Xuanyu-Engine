using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

internal static class XyvTrackReader
{
    private const string Allowed = "id href {http://www.w3.org/1999/xlink}href attributeName attributeType begin dur repeatCount fill calcMode values from to type keyTimes keySplines additive accumulate";
    internal static XyvTrack Read(XyvAnimationInfo info, XElement target, int index)
    {
        var a = info.Attributes;
        string A(string key, string fallback = "") => a.GetValueOrDefault(key, fallback);
        string? unknown = a.Keys.FirstOrDefault(k => !Allowed.Split(' ').Contains(k));
        if (unknown is not null) throw new InvalidDataException($"暂不支持动画参数 {unknown}。");
        if (info.Kind == "animateMotion") throw new InvalidDataException("路径运动暂不求值。");
        if (A("additive", "replace") != "replace" || A("accumulate", "none") != "none")
            throw new InvalidDataException("暂不支持叠加或累积动画。");
        if (A("attributeType", "auto") is not ("auto" or "XML"))
            throw new InvalidDataException("暂不支持 CSS 属性动画。");
        string attribute = info.AttributeName ?? "";
        string? transform = info.Kind == "animateTransform" ? A("type") : null;
        if (transform is not null && attribute != "transform") throw new InvalidDataException("变换动画目标必须是 transform。");
        if (((string?)target.Attribute("style") ?? "").Split(';').Any(s => s.Split(':', 2)[0].Trim() == attribute))
            throw new InvalidDataException("目标的内联 CSS 覆盖该属性，暂不求值。");
        if (XyvSvgAnimationReader.Seconds(info.Begin) is not { } begin || info.DurationSeconds is not { } dur || dur <= 0)
            throw new InvalidDataException("暂仅支持非负数值 begin 与正数有限 dur。");
        double repeat = A("repeatCount", "1") == "indefinite" ? double.PositiveInfinity : XyvTrackValues.Number(A("repeatCount", "1"));
        if (repeat <= 0 || !double.IsFinite(begin + dur * (double.IsPositiveInfinity(repeat) ? 1 : repeat)))
            throw new InvalidDataException("无效重复次数或时长。");
        string fill = A("fill", "remove");
        if (fill is not ("freeze" or "remove")) throw new InvalidDataException("无效 fill 时序参数。");
        string mode = info.CalcMode;
        if (mode is not ("linear" or "discrete" or "spline") || (info.Kind == "set" && mode != "discrete"))
            throw new InvalidDataException($"暂不支持 calcMode={mode}。");
        var values = XyvTrackValues.Read(info, attribute, transform, out bool color);
        if (info.Kind == "animateColor" && !color) throw new InvalidDataException("animateColor 需要颜色属性。");
        var times = ReadTimes(A("keyTimes"), values.Length, mode);
        var splines = ReadSplines(A("keySplines"), values.Length, mode);
        return new(index, attribute, transform, color, begin, dur, repeat, fill == "freeze", mode, values, times, splines);
    }

    private static double[] ReadTimes(string text, int count, string mode)
    {
        var times = text.Length == 0 ? Enumerable.Range(0, count).Select(i =>
            i / (double)(mode == "discrete" ? count : count - 1)).ToArray() :
            text.Split(';').Select(XyvTrackValues.Number).ToArray();
        if (times.Length != count || times[0] != 0 || times[^1] > 1 ||
            (mode != "discrete" && times[^1] != 1) || times.Zip(times.Skip(1)).Any(p => p.First >= p.Second))
            throw new InvalidDataException("keyTimes 必须严格递增，数量匹配，线性/贝塞尔首尾为 0/1。");
        return times;
    }

    private static double[][] ReadSplines(string text, int count, string mode)
    {
        if (mode != "spline")
        {
            if (text.Length != 0) throw new InvalidDataException("keySplines 需要 spline 模式。");
            return [];
        }
        var splines = text.Split(';').Select(XyvTrackValues.Vector).ToArray();
        if (splines.Length != count - 1 || splines.Any(s => s.Length != 4 || s.Any(x => x < 0 || x > 1)))
            throw new InvalidDataException("keySplines 每段需要四个 [0,1] 控制值。");
        return splines;
    }
}