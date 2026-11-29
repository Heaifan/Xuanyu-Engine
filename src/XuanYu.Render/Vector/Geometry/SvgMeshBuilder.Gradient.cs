using System.Numerics;

namespace XuanYu.Render;

internal sealed partial class SvgMeshBuilder
{
    private void Shade(Vector2 a, Vector2 b, Vector2 c, SvgGradient gradient, int depth)
    {
        var centroid = (a + b + c) / 3;
        float ta = gradient.Position(a), tb = gradient.Position(b), tc = gradient.Position(c), tm = gradient.Position(centroid);
        float range = Math.Max(Math.Max(ta, tb), Math.Max(tc, tm)) - Math.Min(Math.Min(ta, tb), Math.Min(tc, tm));
        // 现有七 float 网格以单色小三角近似渐变；限制细分深度，避免无界网格增长。
        if (range > 1f/32 && depth < 5)
        {
            var ab = (a+b)/2; var bc = (b+c)/2; var ca = (c+a)/2;
            Shade(a,ab,ca,gradient,depth+1); Shade(ab,b,bc,gradient,depth+1);
            Shade(ca,bc,c,gradient,depth+1); Shade(ab,bc,ca,gradient,depth+1);
            return;
        }
        var color = gradient.Sample(centroid);
        SolidTriangle(a,b,c,new Vector3(color.X,color.Y,color.Z), Opacity*color.W);
    }
}