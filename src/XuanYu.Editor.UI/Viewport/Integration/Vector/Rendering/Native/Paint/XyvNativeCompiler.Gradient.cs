using System.Numerics;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeCompiler
{
    private IBrush Gradient(XElement e,Rect b,double opacity)
    {
        bool radial=e.Name.LocalName=="radialGradient";
        Check(e,"gradientUnits gradientTransform spreadMethod "+(radial ? "cx cy r fx fy" : "x1 y1 x2 y2"));
        bool user=A(e,"gradientUnits","objectBoundingBox")=="userSpaceOnUse";
        if (!user && A(e,"gradientUnits","objectBoundingBox")!="objectBoundingBox") throw new InvalidDataException("无效 gradientUnits。");
        double X(string key,string fallback) => Coord(A(e,key,fallback),user ? _box.Width : 1,user ? _box.X : 0);
        double Y(string key,string fallback) => Coord(A(e,key,fallback),user ? _box.Height : 1,user ? _box.Y : 0);
        // 原始渐变坐标使用单位圆/单位方形，再通过画笔矩阵映射到几何包围盒。
        RelativePoint P(double x,double y) => new(x,y,RelativeUnit.Absolute);
        GradientBrush brush;
        if (radial)
        {
            double cx=X("cx","50%"),cy=Y("cy","50%"),fx=X("fx",A(e,"cx","50%")),fy=Y("fy",A(e,"cy","50%"));
            double radius=Coord(A(e,"r","50%"),user ? Math.Sqrt((_box.Width*_box.Width+_box.Height*_box.Height)/2) : 1);
            if (radius<=0) throw new InvalidDataException("径向渐变半径必须为正。");
            brush=new RadialGradientBrush { Center=P(cx,cy),GradientOrigin=P(fx,fy),
                RadiusX=new RelativeScalar(radius,RelativeUnit.Absolute),RadiusY=new RelativeScalar(radius,RelativeUnit.Absolute) };
        }
        else brush=new LinearGradientBrush { StartPoint=P(X("x1","0%"),Y("y1","0%")),EndPoint=P(X("x2","100%"),Y("y2","0%")) };
        // Avalonia 12.1.6 的绝对画笔坐标不叠加包围盒原点。
        var absolute=SvgMeshReader.ReadTransform((string?)e.Attribute("gradientTransform"));
        if (!user) absolute*=Matrix3x2.CreateScale((float)b.Width,(float)b.Height)*Matrix3x2.CreateTranslation((float)b.X,(float)b.Y);
        brush.Transform=new MatrixTransform(XyvNativeNode.AvaloniaMatrix(absolute));
        brush.TransformOrigin=new RelativePoint(0,0,RelativeUnit.Absolute);
        brush.Opacity=opacity;
        brush.SpreadMethod=A(e,"spreadMethod","pad") switch { "pad"=>GradientSpreadMethod.Pad,"repeat"=>GradientSpreadMethod.Repeat,"reflect"=>GradientSpreadMethod.Reflect,_=>throw new InvalidDataException("无效 spreadMethod。") };
        brush.GradientStops=Stops(e);
        return brush;
    }
    private static GradientStops Stops(XElement e)
    {
        var result=new GradientStops(); double last=0;
        foreach (var stop in e.Elements())
        {
            if (stop.Name != Ns+"stop") throw new InvalidDataException("渐变只支持 stop。");
            Check(stop,"offset stop-color stop-opacity");
            last=Math.Max(last,Math.Clamp(Coord(A(stop,"offset","0")),0,1));
            var rgb=SvgColor(A(stop,"stop-color","black"));
            byte alpha=(byte)Math.Round(rgb.A*Math.Clamp(Coord(A(stop,"stop-opacity","1")),0,1));
            result.Add(new GradientStop(Color.FromArgb(alpha,rgb.R,rgb.G,rgb.B),last));
        }
        if (result.Count==0) throw new InvalidDataException("渐变没有色标。");
        if (result.Count==1) result.Add(new GradientStop(result[0].Color,1));
        return result;
    }
}