using System.Xml.Linq;
using System.Numerics;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public int GroupLayers(IEnumerable<int> indices)
    {
        if (_compileVisual is null) throw new InvalidOperationException("递归编组需要 CAA 文档。");
        var chosen = indices.Distinct().Order().ToArray();
        if (chosen.Length < 2) throw new InvalidOperationException("请选择至少两个同级图层。");
        var id = Guid.NewGuid();
        Edit(root =>
        {
            var all = Nodes(root).ToArray(); var nodes = chosen.Select(i => all[i]).ToArray();
            var parent = nodes[0].Parent!;
            if (nodes.Any(n => n.Parent != parent)) throw new InvalidOperationException("只能组合相同父级的图层。");
            var siblings = parent.Elements().Where(IsLayerElement).ToArray();
            int first = Array.IndexOf(siblings,nodes[0]);
            if (!siblings.Skip(first).Take(nodes.Length).SequenceEqual(nodes)) throw new InvalidOperationException("请选择连续图层，避免改变遮挡顺序。");
            var group = new XElement(Ns+"g",new XAttribute(IdentityAttribute,id.ToString("N")));
            nodes[0].AddBeforeSelf(group);
            foreach (var node in nodes) { node.Remove(); group.Add(node); }
        });
        return IndexOf(id);
    }
    public int Ungroup(int index)
    {
        if (_compileVisual is null) throw new InvalidOperationException("递归拆组需要 CAA 文档。");
        Guid firstId = Guid.Empty;
        Edit(root =>
        {
            var group = Node(root,index);
            if (group.Name != Ns+"g") throw new InvalidOperationException("请选择编组。");
            if (group.Attributes().Any(a => !a.IsNamespaceDeclaration && a.Name.LocalName is not
                (IdentityAttribute or PivotAttribute or "id" or "transform" or "transform-origin")))
                throw new InvalidOperationException("该组含样式、引用身份或合成效果；暂不能无损拆组。请在组内编辑。");
            if ((string?)group.Attribute("id") is { } svgId && root.Descendants().Attributes().Any(a=>a.Value=="#"+svgId || a.Value.Contains("url(#"+svgId+")",StringComparison.Ordinal)))
                throw new InvalidOperationException("组正在被 SVG 引用，不能拆组。");
            if (group.Elements().Any(e=>!IsLayerElement(e) && e.Name != Ns+"title" && e.Name != Ns+"desc"))
                throw new InvalidOperationException("该组含局部资源，暂不能无损拆组。");
            var children = group.Elements().Where(IsLayerElement).ToArray();
            if (children.Length != 0) firstId = Guid.Parse((string)children[0].Attribute(IdentityAttribute)!);
            foreach (var child in children)
            {
                SetMatrix(child,EffectiveMatrix(child)*EffectiveMatrix(group));
                child.Remove(); group.AddBeforeSelf(child);
            }
            group.Remove();
        });
        return IndexOf(firstId);
    }
    public void DeleteLayers(IEnumerable<int> indices) => Edit(root =>
    {
        var all = Nodes(root).ToArray();
        foreach (var node in indices.Distinct().OrderDescending().Select(i=>all[i])) node.Remove();
    });
    public void AlignLayers(IEnumerable<int> indices, bool horizontal, bool center)
    {
        var items = indices.Distinct().Select(i=>(Index:i,Bounds:LayerBounds(i)))
            .Where(x=>x.Bounds.HasValue).Select(x=>(x.Index,B:x.Bounds!.Value)).ToArray();
        if (items.Length<2) throw new InvalidOperationException("请选择至少两个可见图层。");
        var tree = Tree;
        if (items.Select(x=>tree[x.Index].Parent).Distinct().Count()!=1) throw new InvalidOperationException("仅支持同级对齐。");
        double Value(XyvBounds b) => horizontal ? center ? b.Center.X : b.Left : center ? b.Center.Y : b.Top;
        double target = center ? items.Average(x=>Value(x.B)) : items.Min(x=>Value(x.B));
        Edit(root =>
        {
            foreach (var (i,b) in items)
            {
                var node = Node(root,i); var parent = ParentMatrix(node);
                if (!Matrix3x2.Invert(parent,out var inverse)) throw new InvalidOperationException("父级变换不可逆。");
                float d=(float)(target-Value(b)); var delta=Matrix3x2.CreateTranslation(horizontal?d:0,horizontal?0:d);
                SetMatrix(node,EffectiveMatrix(node)*parent*delta*inverse);
            }
        });
    }
}