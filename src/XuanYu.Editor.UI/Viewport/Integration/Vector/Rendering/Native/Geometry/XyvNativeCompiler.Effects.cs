using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeCompiler
{
    private Geometry? Clip(XyvNativeStyle style)
    {
        string reference=style.Get("clip-path","none"); if (reference=="none") return null;
        var e=Resolve(reference);
        if (e.Name!=Ns+"clipPath") throw new InvalidDataException("无效 clipPath 引用。");
        Check(e,"clipPathUnits transform");
        if (A(e,"clipPathUnits","userSpaceOnUse")!="userSpaceOnUse") throw new InvalidDataException("暂不支持 objectBoundingBox 裁剪。");
        var group=new GeometryGroup { FillRule=FillRule.NonZero,Transform=new MatrixTransform(XyvNativeNode.AvaloniaMatrix(Transform(e))) };
        foreach (var child in e.Elements().Where(IsLayer))
        {
            var s=new XyvNativeStyle(child,null,GeometryAttributes(child.Name.LocalName));
            var g=Shape(child,s,true); g.Transform=new MatrixTransform(XyvNativeNode.AvaloniaMatrix(Transform(child)));
            if (s.IsVisible) group.Children.Add(g);
        }
        return group;
    }
    private (BlurEffect?,Rect?,bool) Filter(XyvNativeStyle style,Geometry? shape,XyvNativeNode[] children)
    {
        string reference=style.Get("filter","none"); if (reference=="none") return (null,null,false);
        var e=Resolve(reference);
        if (e.Name!=Ns+"filter") throw new InvalidDataException("无效 filter 引用。");
        Check(e,"x y width height filterUnits primitiveUnits");
        if (A(e,"primitiveUnits","userSpaceOnUse")!="userSpaceOnUse") throw new InvalidDataException("暂不支持此 primitiveUnits。");
        var (sigma,mergeSource)=ReadBlurFilter(e);
        Rect? bounds=shape?.Bounds;
        foreach (var child in children) if (child.ParentBounds is { } b) bounds=bounds is { } old ? old.Union(b) : b;
        if (bounds is not { } r) return (null,null,false);
        bool user=A(e,"filterUnits","objectBoundingBox")=="userSpaceOnUse";
        if (!user && A(e,"filterUnits","objectBoundingBox")!="objectBoundingBox") throw new InvalidDataException("无效 filterUnits。");
        double V(string key,string fallback,double basis,double origin) => user ? Coord(A(e,key,fallback),basis,origin) : origin+Coord(A(e,key,fallback))*basis;
        var area=new Rect(V("x","-10%",user ? _box.Width:r.Width,user ? _box.X:r.X),V("y","-10%",user ? _box.Height:r.Height,user ? _box.Y:r.Y),
            V("width","120%",user ? _box.Width:r.Width,0),V("height","120%",user ? _box.Height:r.Height,0));
        // Avalonia BlurEffect 半径沿用已有 2σ 映射，非 SVG 像素级等价。
        return (new BlurEffect { Radius=sigma*2 },area,mergeSource);
    }
    private static (double Sigma,bool MergeSource) ReadBlurFilter(XElement filter)
    {
        var items=filter.Elements().ToArray();
        if (items.Length is not (1 or 2) || items[0].Name!=Ns+"feGaussianBlur")
            throw new InvalidDataException("暂仅支持高斯模糊及模糊后叠加原图的滤镜。");
        var blur=items[0]; Check(blur,"stdDeviation in result");
        if (A(blur,"in","SourceGraphic")!="SourceGraphic") throw new InvalidDataException("模糊输入必须为 SourceGraphic。");
        double sigma=N(blur,"stdDeviation");
        if (sigma<0) throw new InvalidDataException("无效 stdDeviation。");
        if (items.Length==1) return (sigma,false);
        var merge=items[1]; string result=A(blur,"result","");
        if (merge.Name!=Ns+"feMerge" || result.Length==0 || result=="SourceGraphic")
            throw new InvalidDataException("暂不支持该滤镜合成拓扑。");
        Check(merge,""); var nodes=merge.Elements().ToArray();
        if (nodes.Length!=2 || nodes.Any(n=>n.Name!=Ns+"feMergeNode") ||
            A(nodes[0],"in","")!=result || A(nodes[1],"in","")!="SourceGraphic")
            throw new InvalidDataException("feMerge 暂仅支持先模糊结果、后 SourceGraphic。");
        foreach (var node in nodes) Check(node,"in");
        return (sigma,true);
    }
}