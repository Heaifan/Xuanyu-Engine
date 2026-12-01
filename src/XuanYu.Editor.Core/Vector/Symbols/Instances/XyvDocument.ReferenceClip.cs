using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private const string InstanceClipAttribute="data-xya-clip";
    public string? ClipObjectKey(int index) => (string?)Node(_state.Root,index).Attribute("id");
    public string? ReferenceClip(int index) => (string?)Node(_state.Root,index).Attribute(InstanceClipAttribute);
    public void SetReferenceClip(int index,int? mask) => Edit(root=>
    {
        var subject=RequireReference(root,index);
        if(mask is null) { subject.SetAttributeValue(InstanceClipAttribute,null); return; }
        var target=RequireReference(root,mask.Value);
        if(ReferenceEquals(subject,target)) throw new InvalidOperationException("不能裁剪自身。");
        if(target.Parent!=subject.Parent) throw new InvalidOperationException("请选择同一编组内的裁剪对象。");
        string id=(string?)target.Attribute("id")??"xya_mask_"+Guid.NewGuid().ToString("N");
        target.SetAttributeValue("id",id); subject.SetAttributeValue(InstanceClipAttribute,"#"+id);
    });
    private static Matrix3x2 UseMatrix(XElement node)
    {
        var matrix=EffectiveMatrix(node);
        return node.Name==Ns+"use" ? Matrix3x2.CreateTranslation(SvgMeshReader.ReadNumber((string?)node.Attribute("x")??"0"),
            SvgMeshReader.ReadNumber((string?)node.Attribute("y")??"0"))*matrix : matrix;
    }
    private static void RemoveDeletedClipTargets(XElement root,XElement previous)
    {
        if(!root.Descendants().Attributes(InstanceClipAttribute).Any()) return;
        var ids=root.Descendants().Attributes("id").Select(a=>"#"+a.Value).ToHashSet();
        var old=previous.Descendants().Attributes("id").Select(a=>"#"+a.Value).ToHashSet();
        root.Descendants().Attributes(InstanceClipAttribute).Where(a=>old.Contains(a.Value)&&!ids.Contains(a.Value)).Remove();
    }
    public static XElement MaterializeInstanceClips(XElement source)
    {
        if(!source.Descendants().Attributes(InstanceClipAttribute).Any()) return source;
        var root=new XElement(source);
        var ids=root.DescendantsAndSelf().Where(n=>n.Attribute("id") is not null).ToDictionary(n=>(string)n.Attribute("id")!);
        int ordinal=0;
        foreach(var subject in root.Descendants().Where(n=>n.Attribute(InstanceClipAttribute) is not null).ToArray())
        {
            string link=(string)subject.Attribute(InstanceClipAttribute)!;
            subject.SetAttributeValue(InstanceClipAttribute,null);
            if(!link.StartsWith('#')||!ids.TryGetValue(link[1..],out var target))
                throw new InvalidDataException("裁剪对象不存在，请同时选择裁剪对象或先解除裁剪。");
            if(!Matrix3x2.Invert(UseMatrix(subject)*ParentMatrix(subject),out var inverse))
                throw new InvalidOperationException("裁剪实例变换不可逆。");
            var shapes=ClipShapes(target,ParentMatrix(target)*inverse,ids).ToArray();
            if(shapes.Length==0) throw new InvalidOperationException("裁剪对象没有可用的封闭几何。");
            string key; do { key="xya_clip_"+ordinal++; } while(ids.ContainsKey(key));
            var defs=root.Element(Ns+"defs"); if(defs is null) { defs=new XElement(Ns+"defs"); root.AddFirst(defs); }
            defs.Add(new XElement(Ns+"clipPath",new XAttribute("id",key),shapes));
            subject.SetAttributeValue("clip-path","url(#"+key+")");
        }
        return root;
    }
    private static IEnumerable<XElement> ClipShapes(XElement node,Matrix3x2 parent,IReadOnlyDictionary<string,XElement> ids)
    {
        var matrix=UseMatrix(node)*parent;
        if(node.Name==Ns+"use")
        {
            string href=(string)node.Attribute("href")!;
            foreach(var shape in ClipShapes(ids[href[1..]],matrix,ids)) yield return shape;
        }
        else if(node.Name==Ns+"g")
        {
            foreach(var child in node.Elements().Where(IsLayerElement))
                foreach(var shape in ClipShapes(child,matrix,ids)) yield return shape;
        }
        else if(node.Name.LocalName is "rect" or "circle" or "ellipse" or "path" or "polygon")
        {
            if(InheritedPaint(node,"fill")=="none") yield break;
            var shape=new XElement(node.Name,node.Attributes().Where(a=>a.Name.LocalName is
                "d" or "points" or "x" or "y" or "width" or "height" or "rx" or "ry" or "cx" or "cy" or "r" or "clip-rule"));
            SetMatrix(shape,matrix); yield return shape;
        }
    }
}