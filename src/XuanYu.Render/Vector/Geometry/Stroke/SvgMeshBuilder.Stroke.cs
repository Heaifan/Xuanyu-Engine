using System.Numerics;

namespace XuanYu.Render;

internal sealed partial class SvgMeshBuilder
{
    public void Stroke(SvgContour contour,Vector3 color,float width,string cap="butt",string join="miter",float miterLimit=4)
    {
        var p=contour.Points.DistinctAdjacent().ToArray();
        if(contour.Closed && p.Length>1 && p[0]==p[^1]) p=p[..^1];
        if(p.Length<2) return;
        int segments=contour.Closed?p.Length:p.Length-1;
        Vector2[] normals=new Vector2[segments];
        for(int i=0;i<segments;i++)
        {
            var a=p[i]; var b=p[(i+1)%p.Length]; var d=Vector2.Normalize(b-a);
            var n=normals[i]=new Vector2(-d.Y,d.X)*(width/2);
            if(!contour.Closed && cap=="square")
            { if(i==0) a-=d*(width/2); if(i==segments-1) b+=d*(width/2); }
            Quad(a+n,b+n,b-n,a-n,color);
        }
        for(int i=contour.Closed?0:1;i<(contour.Closed?p.Length:p.Length-1);i++)
        {
            var a=normals[(i+segments-1)%segments]; var b=normals[i%segments];
            Join(p[i],a,b,color,join,miterLimit); Join(p[i],-a,-b,color,join,miterLimit);
        }
        if(!contour.Closed && cap=="round")
        {
            Arc(p[0],normals[0],MathF.PI,color);
            Arc(p[^1],-normals[^1],MathF.PI,color);
        }
    }
    private void Join(Vector2 p,Vector2 a,Vector2 b,Vector3 color,string join,float limit)
    {
        if(join=="round")
        {
            float angle=MathF.Atan2(a.X*b.Y-a.Y*b.X,Vector2.Dot(a,b));
            Arc(p,a,angle,color); return;
        }
        Triangle(p,p+a,p+b,color);
        if(join=="bevel") return;
        float denominator=Vector2.Dot(a+b,b);
        if(denominator<=0) return;
        var m=(a+b)*(b.LengthSquared()/denominator);
        if(m.LengthSquared()<=limit*limit*b.LengthSquared()) Triangle(p+a,p+m,p+b,color);
    }
    private void Arc(Vector2 center,Vector2 start,float angle,Vector3 color)
    {
        int steps=Math.Max(1,(int)MathF.Ceiling(MathF.Abs(angle)*16/MathF.PI));
        var previous=start;
        for(int i=1;i<=steps;i++)
        {
            var next=Vector2.Transform(start,Matrix3x2.CreateRotation(angle*i/steps));
            Triangle(center,center+previous,center+next,color); previous=next;
        }
    }
}