using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public int AddAnimationChannel(int layer, string property, string from, string to,
        double begin, double duration)
    {
        if (!double.IsFinite(begin) || begin < 0 || !double.IsFinite(duration) || duration <= 0)
            throw new InvalidDataException("开始时间须非负，持续时间须大于零，且均为有限值。");
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from.Contains(';') || to.Contains(';'))
            throw new InvalidDataException("请输入两个独立的原生关键值，不含分号。");
        var root = new XElement(_state.Root);
        var target = Node(root, layer);
        bool transform = property is "translate" or "rotate" or "scale";
        RequireChannelProperty(target.Name.LocalName, property, transform);
        var animation = new XElement(Ns + (transform ? "animateTransform" : "animate"),
            new XAttribute("attributeName", transform ? "transform" : property),
            new XAttribute("values", from.Trim() + ";" + to.Trim()),
            new XAttribute("begin", FormattableString.Invariant($"{begin:R}s")),
            new XAttribute("dur", FormattableString.Invariant($"{duration:R}s")),
            new XAttribute("calcMode", property == "visibility" ? "discrete" : "linear"),
            new XAttribute("keyTimes", "0;1"), new XAttribute("fill", "freeze"));
        if (transform) animation.SetAttributeValue("type", property);
        target.Add(animation);
        int source = root.Descendants().Where(XyvSvgAnimationReader.IsAnimation).ToList().IndexOf(animation);
        new XyvPlayback(root, XyvSvgAnimationReader.Read(root), null).Track(source);
        Commit(root); return source;
    }

    public bool DeleteAnimationChannel(int source)
    {
        var root = new XElement(_state.Root);
        var old = CreatePlayback().Channels;
        var animation = root.Descendants().Where(XyvSvgAnimationReader.IsAnimation).ElementAt(source);
        RequireEditableAnimation(root,animation);
        animation.Remove();
        var next = new XyvPlayback(root, XyvSvgAnimationReader.Read(root), null);
        var valid = next.Channels.Select(c => c.SourceIndex).ToHashSet();
        if (old.Any(c => c.SourceIndex != source && !valid.Contains(c.SourceIndex - (c.SourceIndex > source ? 1 : 0))))
            throw new InvalidDataException("其他动画依赖该通道的时序，请先修改依赖关系再删除。");
        return Commit(root);
    }

    private static void RequireChannelProperty(string kind, string property, bool transform)
    {
        if (transform || property is "opacity" or "fill" or "stroke" or "fill-opacity" or "stroke-opacity" or
            "stroke-width" or "stroke-dashoffset" or "visibility") return;
        string[] geometry = kind switch
        {
            "rect" => ["x", "y", "width", "height", "rx", "ry"],
            "circle" => ["cx", "cy", "r"], "ellipse" => ["cx", "cy", "rx", "ry"],
            "line" => ["x1", "y1", "x2", "y2"], "path" => ["d"],
            "text" or "image" or "use" => ["x", "y"], _ => []
        };
        if (!geometry.Contains(property)) throw new InvalidDataException($"{kind} 不支持新建 {property} 通道。");
    }
}