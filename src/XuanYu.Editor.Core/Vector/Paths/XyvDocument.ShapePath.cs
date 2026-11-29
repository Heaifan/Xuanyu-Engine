using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static (string Data,string Attributes) ShapePath(XElement node)
    {
        double N(string key,double fallback=0)=>node.Attribute(key) is { } a?SvgMeshReader.ReadNumber(a.Value):fallback;
        string F(FormattableString s)=>FormattableString.Invariant(s);
        double x=N("x"),y=N("y"),w=N("width"),h=N("height"),cx=N("cx"),cy=N("cy");
        switch(node.Name.LocalName)
        {
            case "rect":
                double rx=Math.Min(w/2,N("rx",N("ry"))),ry=Math.Min(h/2,N("ry",N("rx")));
                string data=rx==0 || ry==0?F($"M{x} {y} H{x+w} V{y+h} H{x} Z"):
                    F($"M{x+rx} {y} H{x+w-rx} A{rx} {ry} 0 0 1 {x+w} {y+ry} V{y+h-ry} A{rx} {ry} 0 0 1 {x+w-rx} {y+h} H{x+rx} A{rx} {ry} 0 0 1 {x} {y+h-ry} V{y+ry} A{rx} {ry} 0 0 1 {x+rx} {y} Z");
                return (data,"x y width height rx ry");
            case "circle": case "ellipse":
                double a=N("rx",N("r")),b=N("ry",N("r"));
                return (F($"M{cx+a} {cy} A{a} {b} 0 0 1 {cx-a} {cy} A{a} {b} 0 0 1 {cx+a} {cy} Z"),"cx cy r rx ry");
            case "line": return (F($"M{N("x1")} {N("y1")} L{N("x2")} {N("y2")}"),"x1 y1 x2 y2");
            case "polygon": case "polyline":
                var p=SvgMeshReader.ReadNumbers((string?)node.Attribute("points")??"");
                string points=string.Join(" ",Enumerable.Range(0,p.Length/2).Select(i=>F($"{(i==0?'M':'L')}{p[i*2]} {p[i*2+1]}")));
                return (points+(node.Name.LocalName=="polygon"?" Z":""),"points");
            default: throw new InvalidOperationException("仅支持基本图元转路径；引用、文字和组需保留原始结构。");
        }
    }
}