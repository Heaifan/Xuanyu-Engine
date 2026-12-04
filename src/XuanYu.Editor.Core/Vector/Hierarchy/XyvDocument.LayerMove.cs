using System.Numerics;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public enum XyvLayerDrop { Before, Inside, After }

public sealed partial class XyvDocument
{
    public bool MoveLayers(IReadOnlyList<Guid> ids, Guid anchor, XyvLayerDrop drop)
    {
        if (_compileVisual is null) throw new InvalidOperationException("层级拖放需要 CAA 文档。");
        foreach (var id in ids) RequireLayerEditable(IndexOf(id));
        var root = new XElement(_state.Root);
        var nodes = Nodes(root).ToArray();
        var lookup = nodes.ToDictionary(n => Guid.Parse((string)n.Attribute(IdentityAttribute)!));
        var target = lookup[anchor];
        var chosen = ids.Distinct().Select(id => lookup[id]).ToHashSet();
        var moving = nodes.Where(n => chosen.Contains(n) && !n.Ancestors().Any(chosen.Contains)).ToArray();
        if (moving.Length == 0) return false;
        if (drop == XyvLayerDrop.Inside && target.Name != Ns + "g")
            throw new InvalidOperationException("只能拖入编组。");
        var parent = drop == XyvLayerDrop.Inside ? target : target.Parent!;
        if (moving.Any(n => n == target || target.Ancestors().Contains(n)))
            throw new InvalidOperationException("不能拖入自身或自己的后代。");
        foreach (var node in moving) PreserveParent(node, parent);
        foreach (var node in moving) node.Remove();
        if (drop == XyvLayerDrop.Inside) parent.Add(moving);
        else if (drop == XyvLayerDrop.Before) target.AddBeforeSelf(moving);
        else target.AddAfterSelf(moving);
        return Commit(root);
    }

    private static void PreserveParent(XElement node, XElement parent)
    {
        if (node.Parent == parent) return;
        var old = node.Ancestors().ToArray(); var next = parent.AncestorsAndSelf().ToArray();
        var common = old.First(next.Contains);
        var changed = old.TakeWhile(n => n != common).Concat(next.TakeWhile(n => n != common));
        foreach (var group in changed)
        {
            if (group.Name != Ns + "g" || group.Attributes().Any(a => !a.IsNamespaceDeclaration &&
                a.Name.LocalName is not (IdentityAttribute or "id" or "transform")) ||
                HasAnimation(group))
                throw new InvalidOperationException("跨组移动仅支持无局部样式、裁剪或父级动画的普通编组。");
        }
        // 目标对象的 transform 动画会覆盖补偿矩阵；跨组仅允许父级坐标系相同的动画对象。
        var from = ParentMatrix(node); var to = EffectiveMatrix(parent) * ParentMatrix(parent);
        if (from == to) return;
        if (HasAnimation(node) || IsReferenced(node))
            throw new InvalidOperationException("动画对象跨不同坐标系移动可能改变轨迹，暂不允许。");
        if (!Matrix3x2.Invert(to, out var inverse)) throw new InvalidOperationException("目标父级变换不可逆。");
        SetMatrix(node, EffectiveMatrix(node) * from * inverse);
    }
    private static bool HasAnimation(XElement node) => node.Elements().Any(XyvSvgAnimationReader.IsAnimation) ||
        node.AncestorsAndSelf().Last().Descendants().Where(XyvSvgAnimationReader.IsAnimation).Any(a => References(a, node));
    private static bool IsReferenced(XElement node) => node.AncestorsAndSelf().Last().Descendants()
        .Any(a => a.Name == Ns + "use" && References(a, node));
    private static bool References(XElement reference, XElement node) => (string?)node.Attribute("id") is { } id &&
        ((string?)reference.Attribute("href") == "#" + id || (string?)reference.Attribute(XNamespace.Get("http://www.w3.org/1999/xlink") + "href") == "#" + id);

    public bool SetLayersVisible(IReadOnlyList<Guid> ids, bool visible)
    {
        if (_compileVisual is null) throw new InvalidOperationException("图层身份显隐需要 CAA 文档。");
        var root = new XElement(_state.Root);
        var chosen = ids.ToHashSet();
        foreach (var node in Nodes(root).Where(n => chosen.Contains(Guid.Parse((string)n.Attribute(IdentityAttribute)!))))
            node.SetAttributeValue("display", visible ? null : "none");
        return Commit(root, allowLockChange:true);
    }
}