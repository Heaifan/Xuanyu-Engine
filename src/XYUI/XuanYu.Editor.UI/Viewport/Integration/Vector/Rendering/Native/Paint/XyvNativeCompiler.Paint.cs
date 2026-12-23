using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeCompiler
{
    private IBrush? Brush(string value,Rect bounds,double opacity)
    {
        value=value.Trim(); if (value=="none" || opacity==0) return null;
        if (!value.StartsWith("url(")) return new SolidColorBrush(SvgColor(value),opacity);
        var e=Resolve(value);
        if (!_active.Add(e)) throw new InvalidDataException("循环 SVG 绘制资源。");
        try
        {
            return e.Name.LocalName switch
            {
                "linearGradient" or "radialGradient"=>Gradient(e,bounds,opacity),
                "pattern"=>Pattern(e,bounds,opacity),
                _=>throw new InvalidDataException($"暂不支持 SVG 绘制资源：{e.Name.LocalName}。")
            };
        }
        finally { _active.Remove(e); }
    }
    private IPen? Stroke(XyvNativeStyle s,Rect bounds)
    {
        double width=s.Number("stroke-width",1);
        var brush=Brush(s.Get("stroke","none"),bounds,s.Alpha("stroke-opacity"));
        if (brush is null || width<=0) return null;
        var pen=new Pen(brush,width) {
            LineCap=s.Get("stroke-linecap","butt") switch { "butt"=>PenLineCap.Flat,"round"=>PenLineCap.Round,"square"=>PenLineCap.Square,_=>throw new InvalidDataException("无效 stroke-linecap。") },
            LineJoin=s.Get("stroke-linejoin","miter") switch { "miter"=>PenLineJoin.Miter,"round"=>PenLineJoin.Round,"bevel"=>PenLineJoin.Bevel,_=>throw new InvalidDataException("无效 stroke-linejoin。") },
            MiterLimit=s.Number("stroke-miterlimit",4)
        };
        string dash=s.Get("stroke-dasharray","none");
        if (dash!="none")
        {
            var values=SvgMeshReader.ReadNumbers(dash).Select(v=>v/width).ToArray();
            if (values.Any(v=>v<0)) throw new InvalidDataException("无效 stroke-dasharray。");
            if (values.Length%2!=0) values=[..values,..values];
            if (values.Sum()>0) pen.DashStyle=new DashStyle(values,s.Number("stroke-dashoffset",0)/width);
        }
        return pen;
    }
    private static double Coord(string value,double basis=1,double origin=0) => value.EndsWith('%')
        ? origin+SvgMeshReader.ReadNumber(value[..^1])*basis/100 : SvgMeshReader.ReadNumber(value);
    private static Color SvgColor(string value)
    {
        if (value.StartsWith('#') && value.Length==5)
            value="#"+string.Concat(value[1..].Select(ch=>new string(ch,2)));
        if (value.StartsWith('#') && value.Length==9)
            value="#"+value[7..9]+value[1..7];
        return Color.Parse(value);
    }
    private static string A(XElement e,string key,string fallback) => (string?)e.Attribute(key) ?? fallback;
    private static void Check(XElement e,string allowed)
    {
        var names=("id "+allowed).Split(' ',StringSplitOptions.RemoveEmptyEntries);
        foreach (var a in e.Attributes())
            if (!a.IsNamespaceDeclaration && (a.Name.NamespaceName.Length!=0 || !names.Contains(a.Name.LocalName)))
                throw new InvalidDataException($"暂不支持 SVG 资源属性：{e.Name.LocalName}/{a.Name}。");
    }
}