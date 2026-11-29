using System.Numerics;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvPath
{
    public void SetAnchorMode(int index,bool smooth)=>SetAnchorMode(index,smooth?XyvAnchorMode.Smooth:XyvAnchorMode.Straight);
    public IReadOnlyList<(int Segment,XyvPoint Start,XyvPoint End)> LineSegments =>
        _segments.Select((s,i)=>(s,i)).Where(x=>x.s.Op=='L' && x.i>0 && _segments[x.i-1].Op!='Z')
            .Select(x=>(x.i,EndPoint(_segments[x.i-1]),EndPoint(x.s))).ToArray();

    public void SplitLine(int index,double fraction)
    {
        if(_segments[index].Op!='L') throw new InvalidOperationException("请选择直线段。");
        SplitAt(index,fraction);
    }

    public void ConvertLineToCubic(int index)
    {
        var line=Line(index);
        var a=Vector2.Lerp(line.Start,line.End,1f/3); var b=Vector2.Lerp(line.Start,line.End,2f/3);
        _segments[index]=new('C',[a.X,a.Y,b.X,b.Y,line.End.X,line.End.Y]);
    }

    private (Vector2 Start,Vector2 End) Line(int index)
    {
        if(index<=0 || _segments[index].Op!='L' || _segments[index-1].Op=='Z')
            throw new InvalidOperationException("请选择直线段。");
        var a=EndPoint(_segments[index-1]); var b=EndPoint(_segments[index]);
        return (new((float)a.X,(float)a.Y),new((float)b.X,(float)b.Y));
    }
    private static XyvPoint EndPoint(Segment s)=>new(s.Values[^2],s.Values[^1]);
}