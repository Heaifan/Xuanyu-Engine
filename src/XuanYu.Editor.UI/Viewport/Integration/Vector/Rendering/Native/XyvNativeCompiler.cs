using System.Numerics;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Render;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeCompiler
{
    private static readonly XNamespace Ns = "http://www.w3.org/2000/svg";
    private readonly XElement _root;
    private readonly SvgViewBox _box;
    private readonly Dictionary<string,XElement> _ids = new(StringComparer.Ordinal);
    private readonly HashSet<XElement> _active = [];
    public XyvNativeCompiler(XElement root)
    {
        if (root.Name != Ns+"svg") throw new InvalidDataException("缺少 SVG 根节点。");
        if (root.Attribute("transform-origin") is not null) throw new InvalidDataException("暂不支持 SVG 根节点 transform-origin。");
        _root=root; _box=SvgMeshReader.ReadViewBox((string?)root.Attribute("viewBox") ?? "");
        foreach (var e in root.DescendantsAndSelf())
            if ((string?)e.Attribute("id") is { Length: > 0 } id && !_ids.TryAdd(id,e))
                throw new InvalidDataException($"重复 SVG id：{id}。");
    }
    public XyvNativeScene Compile() => new(_box,Visit(_root,null));
    private static bool IsLayer(XElement e) => XyvDocument.IsLayerElement(e);
    private XElement Resolve(string reference)
    {
        reference=reference.Trim();
        if (reference.StartsWith("url(") && reference.EndsWith(')')) reference=reference[4..^1].Trim();
        if (!reference.StartsWith('#') || !_ids.TryGetValue(reference[1..],out var e))
            throw new InvalidDataException($"无效 SVG 本地引用：{reference}。");
        return e;
    }
    private XyvNativeNode Visit(XElement e,XyvNativeStyle? parent,Matrix3x2? parentMatrix=null)
    {
        if (!_active.Add(e)) throw new InvalidDataException("循环 SVG 引用。");
        try { return Build(e,parent,parentMatrix??Matrix3x2.Identity); } finally { _active.Remove(e); }
    }
    private XyvNativeNode Build(XElement e,XyvNativeStyle? parent,Matrix3x2 parentMatrix)
    {
        if (e.Name.Namespace != Ns) throw new InvalidDataException("不支持外部 SVG 命名空间。");
        string kind=e.Name.LocalName;
        if (kind=="svg" && !ReferenceEquals(e,_root)) throw new InvalidDataException("暂不支持嵌套 SVG。");
        var style=new XyvNativeStyle(e,parent,GeometryAttributes(kind));
        var matrix=Transform(e);
        if(kind=="use") matrix=Matrix3x2.CreateTranslation((float)N(e,"x"),(float)N(e,"y"))*matrix;
        var world=matrix*parentMatrix;
        XyvNativeNode[] children=[]; Geometry? shape=null; IBrush? fill=null; IPen? pen=null;
        Geometry? fixedShape=null; Matrix3x2 inverse=Matrix3x2.Identity;
        if (kind is "svg" or "g") children=e.Elements().Where(IsLayer).Select(x=>Visit(x,style,world)).ToArray();
        else if (kind=="use") children=[Visit(Resolve((string?)e.Attribute("href") ?? ""),style,world)];
        else
        {
            shape=Shape(e,style);
            fill=kind=="line" ? null : Brush(style.Get("fill","black"),shape.Bounds,style.Alpha("fill-opacity"));
            pen=Stroke(style,shape.Bounds);
            if(pen is not null && style.Get("vector-effect","none")=="non-scaling-stroke")
            {
                if(pen.Brush is not SolidColorBrush) throw new InvalidDataException("固定线宽暂只支持纯色描边。");
                if(!Matrix3x2.Invert(world,out inverse)) throw new InvalidDataException("固定线宽要求可逆变换。");
                fixedShape=Shape(e,style); fixedShape.Transform=new MatrixTransform(XyvNativeNode.AvaloniaMatrix(world));
            }
        }
        var clip=Clip(style); var (effect,region,mergeSource)=Filter(style,shape,children);
        var node=new XyvNativeNode { Matrix=matrix, IsGroup=kind is "svg" or "g", Hidden=(string?)e.Attribute("display")=="none", Children=children, Shape=shape, Fill=fill, Pen=pen,
            ShapeVisible=style.IsVisible, Clip=clip, Opacity=style.Alpha("opacity"), Effect=effect, FilterRegion=region, MergeSource=mergeSource,
            FixedStrokeShape=fixedShape, StrokeWorld=world, StrokeInverse=inverse };
        node.Measure(); return node;
    }
    private static double N(XElement e,string key,double fallback=0) => e.Attribute(key) is { } a ? SvgMeshReader.ReadNumber(a.Value) : fallback;
    private static Matrix3x2 Transform(XElement e)
    {
        var m=SvgMeshReader.ReadTransform(e);
        if ((string?)e.Attribute("transform-origin") is not { } origin) return m;
        var p=SvgMeshReader.ReadNumbers(origin);
        if (p.Length!=2) throw new InvalidDataException("暂仅支持两个数值的 transform-origin。");
        return Matrix3x2.CreateTranslation(-p[0],-p[1])*m*Matrix3x2.CreateTranslation(p[0],p[1]);
    }
}