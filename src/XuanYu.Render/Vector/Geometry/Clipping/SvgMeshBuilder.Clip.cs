using System.Numerics;
using System.Xml.Linq;

namespace XuanYu.Render;

internal sealed partial class SvgMeshBuilder
{
    public void ClipFrom(int firstVertex,IReadOnlyList<Vector2[]> triangles)
    {
        int start=firstVertex*7;
        var source=_vertices.GetRange(start,_vertices.Count-start).ToArray();
        _vertices.RemoveRange(start,_vertices.Count-start);
        for(int i=0;i<source.Length;i+=21)
            foreach(var mask in triangles)
            {
                List<float[]> polygon=[source[i..(i+7)],source[(i+7)..(i+14)],source[(i+14)..(i+21)]];
                float orientation=ClipCross(mask[1]-mask[0],mask[2]-mask[0]);
                if(orientation==0) continue;
                for(int edge=0;edge<3 && polygon.Count>0;edge++)
                    polygon=ClipEdge(polygon,mask[edge],mask[(edge+1)%3],Math.Sign(orientation));
                for(int k=1;k+1<polygon.Count;k++)
                { _vertices.AddRange(polygon[0]); _vertices.AddRange(polygon[k]); _vertices.AddRange(polygon[k+1]); }
            }
    }
    private static float ClipCross(Vector2 a,Vector2 b)=>a.X*b.Y-a.Y*b.X;
    private static List<float[]> ClipEdge(List<float[]> polygon,Vector2 a,Vector2 b,int sign)
    {
        float Distance(float[] v)=>sign*ClipCross(b-a,new Vector2(v[0],v[1])-a);
        List<float[]> result=[]; var previous=polygon[^1]; float before=Distance(previous);
        foreach(var current in polygon)
        {
            float after=Distance(current);
            if((before>=0)!=(after>=0))
            {
                float t=before/(before-after);
                result.Add(Enumerable.Range(0,7).Select(i=>previous[i]+t*(current[i]-previous[i])).ToArray());
            }
            if(after>=0) result.Add(current);
            previous=current; before=after;
        }
        return result;
    }
}