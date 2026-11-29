using System.Numerics;

namespace XuanYu.Editor.Xyv;

public readonly record struct XyvCurveSegment(int Index,char Kind,XyvPoint Start,XyvPoint Control1,XyvPoint Control2,XyvPoint End)
{
    public XyvPoint Evaluate(double t)
    {
        var a=Lerp(Start,Control1,t); var b=Lerp(Control1,Control2,t); var c=Lerp(Control2,End,t);
        return Kind switch { 'C'=>Lerp(Lerp(a,b,t),Lerp(b,c,t),t),
            'Q'=>Lerp(a,Lerp(Control1,End,t),t), _=>Lerp(Start,End,t) };
    }
    private static XyvPoint Lerp(XyvPoint a,XyvPoint b,double t)=>new(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);
}

public sealed partial class XyvPath
{
    public IReadOnlyList<XyvCurveSegment> Curves
    {
        get
        {
            List<XyvCurveSegment> result=[]; XyvPoint start=default, prior=default;
            for(int i=0;i<_segments.Count;i++)
            {
                var s=_segments[i];
                if(s.Op=='M') { start=prior=EndPoint(s); continue; }
                var end=s.Op=='Z'?start:EndPoint(s);
                if(s.Op is 'L' or 'Q' or 'C' || s.Op=='Z' && prior!=end)
                    result.Add(new(i,s.Op,prior,s.Op is 'Q' or 'C'?new(s.Values[0],s.Values[1]):prior,
                        s.Op=='C'?new(s.Values[2],s.Values[3]):end,end));
                prior=end;
            }
            return result;
        }
    }
    public void SplitAt(int segment,double fraction)
    {
        if(!double.IsFinite(fraction) || fraction<=0 || fraction>=1) throw new ArgumentOutOfRangeException(nameof(fraction));
        var curve=Curves.FirstOrDefault(c=>c.Index==segment);
        if(curve.Kind=='\0') throw new InvalidOperationException("请选择直线或贝塞尔线段，圆弧暂不支持细分。");
        var a=V(curve.Start); var b=V(curve.Control1); var c=V(curve.Control2); var d=V(curve.End);
        Vector2 L(Vector2 x,Vector2 y)=>Vector2.Lerp(x,y,(float)fraction);
        Segment S(char op,params Vector2[] p)=>new(op,p.SelectMany(v=>new[]{v.X,v.Y}).ToArray());
        Segment left;
        if(curve.Kind=='C')
        {
            var ab=L(a,b); var bc=L(b,c); var cd=L(c,d); var e=L(ab,bc); var f=L(bc,cd); var m=L(e,f);
            left=S('C',ab,e,m); _segments[segment]=S('C',f,cd,d);
        }
        else if(curve.Kind=='Q')
        {
            var ab=L(a,b); var bd=L(b,d); left=S('Q',ab,L(ab,bd)); _segments[segment]=S('Q',bd,d);
        }
        else left=S('L',L(a,d));
        ShiftModes(segment,1); _segments.Insert(segment,left);
    }
    private static Vector2 V(XyvPoint p)=>new((float)p.X,(float)p.Y);
}