using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static bool HasFixedScaleStroke(XElement node)
    {
        var declaration=PaintDeclarations(node).LastOrDefault(s=>s.Split(':',2)[0].Trim()=="vector-effect");
        return (declaration is null ? (string?)node.Attribute("vector-effect") : declaration.Split(':',2)[1].Trim())
            == "non-scaling-stroke";
    }

    private static bool LockScaleStrokes(XElement root,XElement node)
    {
        if (node.Name==Ns+"use") return LockReferencedScaleStrokes(root,node);
        if (node.Name==Ns+"g")
        {
            bool changed=false;
            foreach(var child in node.Elements().Where(IsLayerElement).ToArray())
                changed |= LockScaleStrokes(root,child);
            return changed;
        }
        if (node.Name.LocalName is not ("path" or "rect" or "circle" or "ellipse" or "line" or "polygon" or "polyline" or "text"))
            return false;
        if (HasFixedScaleStroke(node)) return false;
        var rest=PaintDeclarations(node).Where(s=>s.Split(':',2)[0].Trim()!="vector-effect").ToArray();
        node.SetAttributeValue("style",rest.Length==0?null:string.Join(';',rest));
        node.SetAttributeValue("vector-effect","non-scaling-stroke");
        return true;
    }

    private static bool LockReferencedScaleStrokes(XElement root,XElement node)
    {
        string href=(string)node.Attribute("href")!;
        var target=root.Descendants().Single(n=>(string?)n.Attribute("id")==href[1..]);
        var copy=new XElement(target);
        bool changed=LockScaleStrokes(root,copy);
        bool managed=ReadReference(node) is not null;
        if (managed) node.SetAttributeValue(StrokeSpaceAttribute,"document");
        if (!changed) return false;
        // 固定线宽是实例覆盖；不能修改其他 use 共享的定义或 XYA 源文件。
        var fragment=new XElement(Ns+"svg",copy);
        RemapClipboardIds(fragment,preserveExternal:true);
        string key=(string)copy.Attribute("id")!;
        var defs=root.Element(Ns+"defs");
        if(defs is null) { defs=new XElement(Ns+"defs"); root.AddFirst(defs); }
        defs.Add(copy);
        node.SetAttributeValue("href","#"+key);
        return true;
    }
}