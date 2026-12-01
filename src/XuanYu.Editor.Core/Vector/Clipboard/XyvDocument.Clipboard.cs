using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public string CopyLayers(IEnumerable<int> indices)
    {
        var root = _state.Root;
        var all = Nodes(root).ToArray();
        var chosen = indices.Distinct().Select(i=>all[i]).ToHashSet();
        var selected = all.Where(n=>chosen.Contains(n) && !n.Ancestors().Any(chosen.Contains)).ToArray();
        if (selected.Length == 0) throw new InvalidOperationException("请先选择图层。");
        var fragment = new XElement(Ns+"svg", root.Attributes());
        fragment.Add(root.Elements(Ns+"defs").Select(n=>new XElement(n)));
        foreach (var node in root.Elements().Where(IsLayerElement))
            if (CopyBranch(node, selected) is { } branch) fragment.Add(branch);
        var ids = fragment.Descendants().Attributes("id").Select(a=>a.Value).ToHashSet();
        fragment.Add(root.Elements().Where(XyvSvgAnimationReader.IsAnimation)
            .Where(n=>ids.Contains(((string?)n.Attribute("href") ?? "").TrimStart('#'))).Select(n=>new XElement(n)));
        return fragment.ToString();
    }
    private static XElement? CopyBranch(XElement node, XElement[] selected)
    {
        if (selected.Contains(node)) return new XElement(node);
        if (!selected.Any(s=>s.Ancestors().Contains(node))) return null;
        var branch = new XElement(node.Name, node.Attributes());
        branch.Add(node.Elements().Where(n=>!IsLayerElement(n)).Select(n=>new XElement(n)));
        foreach (var child in node.Elements().Where(IsLayerElement))
            if (CopyBranch(child, selected) is { } copy) branch.Add(copy);
        return branch;
    }
    public int[] PasteLayers(string clipboard, double offset = 0)
    {
        using var source = new StringReader(clipboard);
        using var reader = System.Xml.XmlReader.Create(source, ReaderSettings());
        var fragment = ReadRoot(reader);
        var ignored = new[] { "viewBox", "width", "height", "transform", "transform-origin", "id", "version", SymbolKindAttribute, "role", "aria-label", "aria-hidden" };
        static IEnumerable<string> RootStyle(XElement root,string[] skip) => root.Attributes().Where(a=>!a.IsNamespaceDeclaration&&!skip.Contains(a.Name.LocalName)).Select(a=>a.ToString()).Order();
        if(!RootStyle(fragment,ignored).SequenceEqual(RootStyle(_state.Root,ignored)))
            throw new InvalidOperationException("两个文档的根样式不同，暂不能无损复制。");
        if (SymbolKind != SymbolDocumentKind.Composite && ReadReferences(fragment).Length > 0)
            throw new InvalidOperationException("资产引用只能粘贴到复合符号；请先解除引用。");
        RemapClipboardIds(fragment);
        var children = fragment.Elements().Where(IsLayerElement).ToArray();
        if (children.Length == 0) throw new InvalidOperationException("剪贴板中没有图层。");
        var ids = children.Select(n=> { var id=Guid.NewGuid(); n.SetAttributeValue(IdentityAttribute,id.ToString("N")); return id; }).ToArray();
        var matrix = EffectiveMatrix(fragment);
        if (!System.Numerics.Matrix3x2.Invert(EffectiveMatrix(_state.Root),out var inverse))
            throw new InvalidOperationException("目标根变换不可逆。");
        if (matrix != EffectiveMatrix(_state.Root) && fragment.Descendants().Any(XyvSvgAnimationReader.IsAnimation))
            throw new InvalidOperationException("含动画图层暂不支持跨不同根变换复制。");
        Edit(root=>
        {
            foreach (var resource in fragment.Elements().Where(n=>!IsLayerElement(n)))
                if (resource.Name == Ns+"defs" || XyvSvgAnimationReader.IsAnimation(resource)) root.Add(new XElement(resource));
            foreach (var node in children)
            {
                var clone = new XElement(node);
                if (matrix != EffectiveMatrix(root) || offset != 0)
                {
                    if (clone.DescendantsAndSelf().Any(XyvSvgAnimationReader.IsAnimation))
                        throw new InvalidOperationException("含动画图层请使用原位粘贴。");
                    SetMatrix(clone, EffectiveMatrix(clone)*matrix*System.Numerics.Matrix3x2.CreateTranslation((float)offset,(float)offset)*inverse);
                }
                root.Add(clone);
            }
        });
        return ids.Select(IndexOf).Where(i=>i>=0).ToArray();
    }
}