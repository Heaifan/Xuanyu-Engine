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
            group.Children.Add(g);
        }
        return group;
    }
    private (BlurEffect?,Rect?) Filter(XyvNativeStyle style,Geometry? shape,XyvNativeNode[] children)
    {
        string reference=style.Get("filter","none"); if (reference=="none") return (null,null);
        var e=Resolve(reference);
        if (e.Name!=Ns+"filter") throw new InvalidDataException("无效 filter 引用。");
        Check(e,"x y width height filterUnits primitiveUnits");
        if (A(e,"primitiveUnits","userSpaceOnUse")!="userSpaceOnUse") throw new InvalidDataException("暂不支持此 primitiveUnits。");
        var items=e.Elements().ToArray();
        if (items.Length!=1 || items[0].Name!=Ns+"feGaussianBlur") throw new InvalidDataException("暂仅支持单一 feGaussianBlur。");
        Check(items[0],"stdDeviation"); double sigma=N(items[0],"stdDeviation");
        if (sigma<0) throw new InvalidDataException("无效 stdDeviation。");
        Rect? bounds=shape?.Bounds;
        foreach (var child in children) if (child.ParentBounds is { } b) bounds=bounds is { } old ? old.Union(b) : b;
        if (bounds is not { } r) return (null,null);
        bool user=A(e,"filterUnits","objectBoundingBox")=="userSpaceOnUse";
        if (!user && A(e,"filterUnits","objectBoundingBox")!="objectBoundingBox") throw new InvalidDataException("无效 filterUnits。");
        double V(string key,string fallback,double basis,double origin) => user ? Coord(A(e,key,fallback),basis,origin) : origin+Coord(A(e,key,fallback))*basis;
        var area=new Rect(V("x","-10%",user ? _box.Width:r.Width,user ? _box.X:r.X),V("y","-10%",user ? _box.Height:r.Height,user ? _box.Y:r.Y),
            V("width","120%",user ? _box.Width:r.Width,0),V("height","120%",user ? _box.Height:r.Height,0));
        // Avalonia BlurEffect 的半径与 SVG sigma 并非同一参数；2σ 作为当前映射，C 轮对照原稿。
        return (new BlurEffect { Radius=sigma*2 },area);
    }
}