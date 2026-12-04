using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    internal void ScaleLayer(int index, Matrix3x2 delta)
    {
        if (delta.IsIdentity) return;
        var node = Node(_state.Root,index);
        var world = EffectiveMatrix(node)*ParentMatrix(node);
        if (Matrix3x2.Invert(world,out var inverse))
        {
            var local = world*delta*inverse;
            if (Math.Abs(local.M12)<1e-5 && Math.Abs(local.M21)<1e-5 && local.M11>0 && local.M22>0 &&
                Animations.Count==0 && !PaintValue(index,"fill").StartsWith("url(") && !PaintValue(index,"stroke").StartsWith("url(") &&
                node.Attribute("clip-path") is null && node.Attribute("filter") is null && node.Attribute("style") is null &&
                node.Name.LocalName is ("rect" or "line" or "circle" or "ellipse"))
            {
                Edit(root =>
                {
                    var target=Node(root,index);
                    LockScaleStrokes(root,target);
                    ResizePrimitive(target,local);
                });
                return;
            }
        }
        TransformLayer(index,delta,lockStroke:true);
    }

    private static void ResizePrimitive(XElement node, Matrix3x2 m)
    {
        double N(string key, double fallback=0) => node.Attribute(key) is { } a ? SvgMeshReader.ReadNumber(a.Value) : fallback;
        void Set(string key,double value) => node.SetAttributeValue(key,value);
        void Move(string x,string y)
        { var p=Project(new(N(x),N(y)),m); Set(x,p.X); Set(y,p.Y); }
        switch(node.Name.LocalName)
        {
            case "rect":
                Move("x","y"); Set("width",N("width")*m.M11); Set("height",N("height")*m.M22);
                if(node.Attribute("rx") is not null || node.Attribute("ry") is not null)
                { double rx=N("rx",N("ry")),ry=N("ry",rx); Set("rx",rx*m.M11); Set("ry",ry*m.M22); }
                break;
            case "line": Move("x1","y1"); Move("x2","y2"); break;
            default:
                Move("cx","cy"); double r=N("r"), a=N("rx",r)*m.M11, b=N("ry",r)*m.M22;
                if(node.Name.LocalName=="circle" && Math.Abs(a-b)<1e-6) Set("r",a);
                else { node.Name=Ns+"ellipse"; node.SetAttributeValue("r",null); Set("rx",a); Set("ry",b); }
                break;
        }
        if(node.Attribute(PivotAttribute) is { } pivot)
        {
            var p=SvgMeshReader.ReadNumbers(pivot.Value); var q=Project(new(p[0],p[1]),m);
            node.SetAttributeValue(PivotAttribute,FormattableString.Invariant($"{q.X} {q.Y}"));
        }
    }

    public (double Min,double Max) DocumentStrokeWidth(int index)
    {
        var node=Node(_state.Root,index);
        var m=EffectiveMatrix(node)*ParentMatrix(node);
        if (ReadReference(node) is not null && (string?)node.Attribute(StrokeSpaceAttribute)=="document")
        {
            double fixedWidth=SvgMeshReader.ReadNumber(ReferencePaintValue(index,"stroke-width"));
            return (fixedWidth,fixedWidth);
        }
        double w=SvgMeshReader.ReadNumber(PaintValue(index,"stroke-width"));
        if (HasFixedScaleStroke(node)) return (w,w);
        double a=(double)m.M11*m.M11+(double)m.M12*m.M12;
        double b=(double)m.M21*m.M21+(double)m.M22*m.M22;
        double c=(double)m.M11*m.M21+(double)m.M12*m.M22;
        double d=Math.Sqrt((a-b)*(a-b)+4*c*c);
        return (w*Math.Sqrt(Math.Max(0,(a+b-d)/2)),w*Math.Sqrt(Math.Max(0,(a+b+d)/2)));
    }
}