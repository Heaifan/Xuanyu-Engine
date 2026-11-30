using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

internal static class XyvTrackReader
{
    private const string Allowed = "id href {http://www.w3.org/1999/xlink}href attributeName attributeType begin dur repeatCount fill calcMode values from to type keyTimes keySplines additive accumulate";
    private const string MotionAllowed = "id href {http://www.w3.org/1999/xlink}href begin dur repeatCount fill calcMode path rotate keyPoints keyTimes keySplines additive accumulate";
    internal static XyvTrack Read(XyvAnimationInfo info, XElement target, int index, double? resolvedBegin = null)
    {
        var a = info.Attributes;
        string A(string key, string fallback = "") => a.GetValueOrDefault(key, fallback);
        bool motion = info.Kind == "animateMotion";
        string? unknown = a.Keys.FirstOrDefault(k => !(motion ? MotionAllowed : Allowed).Split(' ').Contains(k));
        if (unknown is not null) throw new InvalidDataException($"暂不支持动画参数 {unknown}。");
        if (A("additive", "replace") != "replace" || A("accumulate", "none") != "none")
            throw new InvalidDataException("暂不支持叠加或累积动画。");
        if (A("attributeType", "auto") is not ("auto" or "XML")) throw new InvalidDataException("暂不支持 CSS 属性动画。");
        string attribute = motion ? "motion" : info.AttributeName ?? "";
        string? transform = info.Kind == "animateTransform" ? A("type") : null;
        if (transform is not null && attribute != "transform") throw new InvalidDataException("变换动画目标必须是 transform。");
        if (((string?)target.Attribute("style") ?? "").Split(';').Any(s => s.Split(':', 2)[0].Trim() == attribute))
            throw new InvalidDataException("目标的内联 CSS 覆盖该属性，暂不求值。");
        if ((resolvedBegin ?? XyvSvgAnimationReader.Seconds(info.Begin)) is not { } begin || info.DurationSeconds is not { } dur || dur <= 0)
            throw new InvalidDataException("暂仅支持非负数值 begin 与正数有限 dur。");
        double repeat = A("repeatCount", "1") == "indefinite" ? double.PositiveInfinity : XyvTrackValues.Number(A("repeatCount", "1"));
        if (repeat <= 0 || !double.IsFinite(begin + dur * (double.IsPositiveInfinity(repeat) ? 1 : repeat)))
            throw new InvalidDataException("无效重复次数或时长。");
        string fill = A("fill", "remove");
        if (fill is not ("freeze" or "remove")) throw new InvalidDataException("无效 fill 时序参数。");
        string mode = info.CalcMode;
        if (mode is not ("linear" or "discrete" or "spline") && !(motion && mode == "paced") ||
            (info.Kind == "set" || attribute == "visibility") && mode != "discrete")
            throw new InvalidDataException($"暂不支持 calcMode={mode}。");
        XyvPathMorph? shape = null; XyvMotionPath? route = null; bool color = false;
        double[][] values;
        if (motion)
        {
            if (target.Attribute("transform-origin") is not null) throw new InvalidDataException("带 transform-origin 的路径运动暂不支持。");
            route = new(A("path"), A("rotate", "0"));
            if (mode == "paced" && (a.ContainsKey("keyPoints") || a.ContainsKey("keyTimes") || a.ContainsKey("keySplines")))
                throw new InvalidDataException("paced 路径运动暂只支持隐式首尾进度。");
            if (a.ContainsKey("keyPoints") && !a.ContainsKey("keyTimes")) throw new InvalidDataException("keyPoints 需要 keyTimes。");
            values = A("keyPoints", "0;1").Split(';').Select(v => new[] { XyvTrackValues.Number(v) }).ToArray();
            if (values.Length < 2 || values.Any(v => v[0] < 0 || v[0] > 1)) throw new InvalidDataException("keyPoints 需要至少两个 [0,1] 进度。");
        }
        else if (attribute == "d")
        {
            if (target.Name.LocalName != "path" || info.Kind != "animate") throw new InvalidDataException("d 形变需要 path 目标及 animate。");
            var raw = XyvTrackValues.Raw(info);
            shape = XyvPathMorph.Read(raw[0]).Shape; values = raw.Select(shape.ReadMatching).ToArray();
        }
        else values = XyvTrackValues.Read(info, attribute, transform, out color);
        if (info.Kind == "animateColor" && !color) throw new InvalidDataException("animateColor 需要颜色属性。");
        var times = ReadTimes(A("keyTimes"), values.Length, mode);
        var splines = ReadSplines(A("keySplines"), values.Length, mode);
        return new(index, attribute, transform, color, begin, dur, repeat, fill == "freeze", mode, values, times, splines, shape, route);
    }

    private static double[] ReadTimes(string text, int count, string mode)
    {
        var times = text.Length == 0 ? Enumerable.Range(0, count).Select(i =>
            i / (double)(mode == "discrete" ? count : count - 1)).ToArray() :
            text.Split(';').Select(XyvTrackValues.Number).ToArray();
        if (times.Length != count || times[0] != 0 || times[^1] > 1 ||
            (mode != "discrete" && times[^1] != 1) || times.Zip(times.Skip(1)).Any(p => p.First >= p.Second))
            throw new InvalidDataException("keyTimes 必须严格递增，数量匹配，非阶跃首尾为 0/1。");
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