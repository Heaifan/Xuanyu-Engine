using System.Xml.Linq;

namespace XuanYu.Render;

internal sealed class SvgResources
{
    private readonly Dictionary<string, XElement> _ids = new(StringComparer.Ordinal);
    private readonly HashSet<XElement> _active = [];
    public SvgResources(XElement root)
    {
        foreach (var node in root.DescendantsAndSelf())
            if ((string?)node.Attribute("id") is { Length: > 0 } id && !_ids.TryAdd(id, node))
                throw new InvalidDataException($"重复 SVG id：{id}。");
    }

    public XElement Resolve(string reference)
    {
        if (!reference.StartsWith('#') || !_ids.TryGetValue(reference[1..], out var node))
            throw new InvalidDataException($"无效或不支持的 SVG 本地引用：{reference}。");
        return node;
    }

    public XElement Enter(string reference)
    {
        var node = Resolve(reference);
        if (!_active.Add(node)) throw new InvalidDataException($"循环 SVG 引用：{reference}。");
        return node;
    }

    public void Leave(XElement node) => _active.Remove(node);
}