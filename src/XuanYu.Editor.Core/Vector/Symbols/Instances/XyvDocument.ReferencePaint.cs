using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static readonly string[] ReferencePaintNames = ["fill", "stroke", "stroke-width"];
    private static bool HasReferenceOverrides(XElement node) =>
        ReferencePaintNames.Any(n=>node.Attribute(n) is not null) || node.Attribute(ReferenceOffsetsAttribute) is not null ||
        node.Attribute(StrokeSpaceAttribute) is not null || node.Attribute(ClockAttribute) is not null;

    public string ReferencePaintValue(int index,string name)
    {
        var node=Node(_state.Root,index);
        if (ReadReference(node) is null) return PaintValue(index,name);
        if (name=="opacity") return (string?)node.Attribute(name) ?? "1";
        if (node.Attribute(name) is { } value) return value.Value;
        var values=PaintedShapes(CachedGeometry(_state.Root,node))
            .Where(n=>name!="stroke-width" || InheritedPaint(n,"stroke")!="none")
            .Select(n=>InheritedPaint(n,name)).Distinct().ToArray();
        return values.FirstOrDefault(v=>v!="none") ?? values.FirstOrDefault() ?? PaintValue(index,name);
    }

    public void SetReferencePaint(VectorAssetLibrary library,int index,string name,string? value,Guid? owner=null)
        => SetReferencePaint(library,[index],name,value,owner);

    public void SetReferencePaint(VectorAssetLibrary library,IReadOnlyList<int> indices,string name,string? value,Guid? owner=null)
    {
        if (!ReferencePaintNames.Contains(name) && name!="opacity") throw new ArgumentException("未知实例外观属性。");
        if (name=="stroke-width" && value is not null && SvgMeshReader.ReadNumber(value)<0)
            throw new ArgumentException("线宽不能为负数。");
        if (name=="opacity" && value is not null && SvgMeshReader.ReadNumber(value) is <0 or >1)
            throw new ArgumentException("透明度请输入 0～1。");
        Edit(root=>
        {
            foreach (int index in indices) RequireReference(root,index).SetAttributeValue(name,value);
            ResolveReferences(root,new ReferenceLoad(library,owner is { } id?[id]:[]));
        });
    }

    public void ResetReferencePaint(VectorAssetLibrary library,int index,Guid? owner=null) => Edit(root=>
    {
        var node=Node(root,index);
        if(ReadReference(node) is null) throw new InvalidOperationException("请选择资产引用。");
        foreach(var name in ReferencePaintNames.Append("opacity").Append(StrokeSpaceAttribute)) node.SetAttributeValue(name,null);
        ResolveReferences(root,new ReferenceLoad(library,owner is { } id?[id]:[]));
    });

    private static IEnumerable<XElement> PaintedShapes(XElement source) => source.Descendants()
        .Where(n=>n.Name.Namespace==Ns && n.Name.LocalName is ("path" or "rect" or "circle" or "ellipse" or "line" or "polygon" or "polyline" or "text") &&
            !n.Ancestors().Any(a=>a.Name.LocalName is "clipPath" or "filter" or "mask" or "pattern"));

    private static string InheritedPaint(XElement node,string name)
    {
        foreach(var ancestor in node.AncestorsAndSelf())
        {
            var declaration=PaintDeclarations(ancestor).LastOrDefault(s=>s.Split(':',2)[0].Trim()==name);
            if(declaration is not null) return declaration.Split(':',2)[1].Trim();
            if(ancestor.Attribute(name) is { } a) return a.Value;
        }
        return name switch { "fill"=>"black", "stroke"=>"none", _=>"1" };
    }

    private static void ApplyReferencePaint(XElement source,XElement instance)
    {
        foreach(var shape in PaintedShapes(source))
        {
            bool hasFill=shape.Name.LocalName!="line" && InheritedPaint(shape,"fill")!="none";
            bool hasStroke=InheritedPaint(shape,"stroke")!="none";
            if ((string?)instance.Attribute(StrokeSpaceAttribute)=="document" && hasStroke)
            {
                var rest=PaintDeclarations(shape).Where(s=>s.Split(':',2)[0].Trim()!="vector-effect").ToArray();
                shape.SetAttributeValue("style",rest.Length==0?null:string.Join(';',rest));
                shape.SetAttributeValue("vector-effect","non-scaling-stroke");
            }
            foreach(var name in ReferencePaintNames)
            {
                if(instance.Attribute(name) is not { } a || (name=="fill"?!hasFill:!hasStroke)) continue;
                var rest=PaintDeclarations(shape).Where(s=>s.Split(':',2)[0].Trim()!=name).ToArray();
                shape.SetAttributeValue("style",rest.Length==0?null:string.Join(';',rest));
                shape.SetAttributeValue(name,a.Value);
            }
        }
    }
}