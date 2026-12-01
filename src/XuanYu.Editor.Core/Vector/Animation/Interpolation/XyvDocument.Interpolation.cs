using System.Globalization;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public readonly record struct Spline(double X1, double Y1, double X2, double Y2)
    {
        public static Spline Linear => new(0, 0, 1, 1);
        public static Spline Ease => new(.25, .1, .25, 1);
        public static Spline EaseIn => new(.42, 0, 1, 1);
        public static Spline EaseOut => new(0, 0, .58, 1);
        public static Spline EaseInOut => new(.42, 0, .58, 1);
        internal double[] Values => [X1, Y1, X2, Y2];
        internal static Spline Read(double[] p) => new(p[0], p[1], p[2], p[3]);
        internal string ToSvg() => string.Join(" ", Values.Select(FormatInterpolationNumber));
    }

    public (string Mode, IReadOnlyList<double> Times, IReadOnlyList<Spline> Splines)
        GetAnimationInterpolation(int channel)
    {
        return CreatePlayback().GetAnimationInterpolation(channel);
    }

    public bool SetAnimationInterpolation(int channel, string mode)
    {
        if (mode is not ("linear" or "discrete" or "spline"))
            throw new InvalidDataException("不支持的插值模式。");
        var root = new XElement(_state.Root);
        var (node, track) = ReadInterpolation(root, channel);
        if (track.Mode == mode) return false;
        RequireEditableAnimation(root,node);
        RequireInterpolation(node, track);
        WriteInterpolation(node, track, mode, DefaultSplines(track));
        ReadInterpolation(root, channel);
        return Commit(root);
    }

    public bool SetAnimationSpline(int channel, int segment, Spline spline)
    {
        if (spline.Values.Any(v => !double.IsFinite(v) || v < 0 || v > 1))
            throw new InvalidDataException("贝塞尔控制值必须位于 [0,1]。");
        var root = new XElement(_state.Root);
        var (node, track) = ReadInterpolation(root, channel);
        RequireEditableAnimation(root,node);
        RequireInterpolation(node, track);
        if (segment < 0 || segment >= track.Times.Length - 1)
            throw new InvalidDataException("无效的插值区间。");
        var splines = track.Mode == "spline" ? track.Splines.Select(Spline.Read).ToArray() : DefaultSplines(track);
        if (track.Mode == "spline" && splines[segment] == spline) return false;
        splines[segment] = spline;
        WriteInterpolation(node, track, "spline", splines);
        ReadInterpolation(root, channel);
        return Commit(root);
    }

    private static (XElement Node, XyvTrack Track) ReadInterpolation(XElement root, int channel)
    {
        var node = root.Descendants().Where(XyvSvgAnimationReader.IsAnimation).ElementAt(channel);
        var playback = new XyvPlayback(root, XyvSvgAnimationReader.Read(root), null);
        return (node, playback.Track(channel));
    }

    private static void RequireInterpolation(XElement node, XyvTrack track)
    {
        if (node.Name.LocalName == "set" || track.Attribute == "visibility" || track.Mode == "paced")
            throw new InvalidDataException("该通道使用固定或 paced 插值，请保留原有模式。");
    }

    private static Spline[] DefaultSplines(XyvTrack track) =>
        Enumerable.Repeat(Spline.Linear, track.Times.Length - 1).ToArray();

    private static void WriteInterpolation(XElement node, XyvTrack track, string mode, Spline[] splines)
    {
        var times = track.Times.ToArray();
        // 连续插值要求末帧位于周期末尾；阶跃则允许提前到达末值。
        if (mode != "discrete") times[^1] = 1;
        node.SetAttributeValue("calcMode", mode);
        node.SetAttributeValue("keyTimes", string.Join(";", times.Select(FormatInterpolationNumber)));
        node.SetAttributeValue("keySplines", mode == "spline" ? string.Join(";", splines.Select(s => s.ToSvg())) : null);
    }

    private static string FormatInterpolationNumber(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}