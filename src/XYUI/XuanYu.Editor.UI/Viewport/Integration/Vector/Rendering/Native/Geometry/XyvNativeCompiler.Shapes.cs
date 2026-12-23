using System.Globalization;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeCompiler
{
    private static string GeometryAttributes(string kind) => kind switch
    {
        "svg" => "viewBox width height", "g" => "", "use" => "href x y",
        "rect" => "x y width height rx ry", "circle" => "cx cy r", "ellipse" => "cx cy rx ry",
        "line" => "x1 y1 x2 y2", "path" => "d", "polygon" or "polyline" => "points",
        "text" => "x y", _ => throw new InvalidDataException($"暂不支持 SVG 图元：{kind}。")
    };
    private static Geometry Shape(XElement e,XyvNativeStyle style,bool clipping=false)
    {
        double x=N(e,"x"), y=N(e,"y"), cx=N(e,"cx"), cy=N(e,"cy");
        double Size(string name,double fallback=0)
        {
            double value=N(e,name,fallback);
            return value>=0 ? value : throw new InvalidDataException($"无效 SVG 尺寸：{name}。");
        }
        string rule=style.Get(clipping ? "clip-rule" : "fill-rule","nonzero") switch
        { "evenodd"=>"F0 ","nonzero"=>"F1 ",_=>throw new InvalidDataException("无效填充规则。") };
        switch (e.Name.LocalName)
        {
            case "rect":
                double w=Size("width"),h=Size("height"),rx=Size("rx",Size("ry")),ry=Size("ry",rx);
                return new RectangleGeometry(new Rect(x,y,w,h),Math.Min(rx,w/2),Math.Min(ry,h/2));
            case "circle":
                double r=Size("r"); return new EllipseGeometry(new Rect(cx-r,cy-r,2*r,2*r));
            case "ellipse":
                double a=Size("rx"),b=Size("ry"); return new EllipseGeometry(new Rect(cx-a,cy-b,2*a,2*b));
            case "line": return new LineGeometry(new Point(N(e,"x1"),N(e,"y1")),new Point(N(e,"x2"),N(e,"y2")));
            case "path": return StreamGeometry.Parse(rule+((string?)e.Attribute("d") ?? ""));
            case "polygon": case "polyline":
                var points=SvgMeshReader.ReadNumbers((string?)e.Attribute("points") ?? "");
                if (points.Length<2 || points.Length%2!=0) throw new InvalidDataException("无效 SVG points。");
                var path=new StreamGeometry();
                using (var c=path.Open())
                {
                    c.SetFillRule(rule=="F0 " ? FillRule.EvenOdd : FillRule.NonZero);
                    c.BeginFigure(new Point(points[0],points[1]),true);
                    for (int i=2;i<points.Length;i+=2) c.LineTo(new Point(points[i],points[i+1]));
                    c.EndFigure(e.Name.LocalName=="polygon");
                }
                return path;
            case "text": return TextShape(e,style,x,y);
            default: throw new InvalidDataException($"暂不支持 SVG 图元：{e.Name.LocalName}。");
        }
    }
    private static Geometry TextShape(XElement e,XyvNativeStyle style,double x,double y)
    {
        if (e.Elements().Any(IsLayer)) throw new InvalidDataException("暂不支持 SVG tspan。");
        string text=string.Concat(e.Nodes().OfType<XText>().Select(t=>t.Value));
        string family=style.Get("font-family","Arial").Replace("'","").Replace("\"","");
        var face=new Typeface(new FontFamily(family));
        var formatted=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,style.Number("font-size",16),Brushes.Black);
        var weight=style.Get("font-weight","400");
        formatted.SetFontWeight(weight=="bold" ? FontWeight.Bold : weight=="normal" ? FontWeight.Normal : (FontWeight)(int)SvgMeshReader.ReadNumber(weight));
        double spacing=style.Number("letter-spacing",0);
        double width=formatted.WidthIncludingTrailingWhitespace+Math.Max(0,text.Length-1)*spacing;
        x-=style.Get("text-anchor","start") switch { "middle"=>width/2,"end"=>width,_=>0 };
        if (spacing==0) return formatted.BuildGeometry(new Point(x,y-formatted.Baseline)) ?? new GeometryGroup();
        var group=new GeometryGroup { FillRule=FillRule.NonZero };
        // 带间距的简单编号按字符排布；复杂文字 shaping 留待专门支持。
        foreach (char ch in text)
        {
            var glyph=new FormattedText(ch.ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,style.Number("font-size",16),Brushes.Black);
            glyph.SetFontWeight(weight=="bold" ? FontWeight.Bold : weight=="normal" ? FontWeight.Normal : (FontWeight)(int)SvgMeshReader.ReadNumber(weight));
            if (glyph.BuildGeometry(new Point(x,y-glyph.Baseline)) is { } geometry) group.Children.Add(geometry);
            x+=glyph.WidthIncludingTrailingWhitespace+spacing;
        }
        return group;
    }
}