using System.Numerics;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvPath
{
    private (int First,int End,bool Duplicate) Subpath(int index)
    {
        int first=index; while(first>0 && _segments[first].Op!='M') first--;
        int end=first+1; while(end<_segments.Count && _segments[end].Op is not ('M' or 'Z')) end++;
        bool duplicate=end<_segments.Count && _segments[end].Op=='Z' && end>first+1 && EndPoint(_segments[first])==EndPoint(_segments[end-1]);
        return (first,end,duplicate);
    }
    private int CanonicalAnchor(int index)
    {
        var (first,end,duplicate)=Subpath(index);
        return duplicate && index==end-1?first:index;
    }
    private (int Incoming,int Outgoing) Adjacent(int index)
    {
        var (first,end,duplicate)=Subpath(index);
        int incoming=index==first?(duplicate?end-1:-1):index;
        return (incoming,index+1<end?index+1:-1);
    }
    private void MaterializeClose(int index)
    {
        var (first,end,duplicate)=Subpath(index);
        if(duplicate || end>=_segments.Count || _segments[end].Op!='Z' || end<=first+1 || (index!=first && index!=end-1)) return;
        var p=EndPoint(_segments[first]); ShiftModes(end,1); _segments.Insert(end,new('L',[(float)p.X,(float)p.Y]));
    }
    private void MakeCubic(int index)
    {
        var s=_segments[index];
        if(s.Op=='C') return;
        if(s.Op=='L') { ConvertLineToCubic(index); return; }
        if(s.Op!='Q') throw new InvalidOperationException("圆弧节点暂不能转换控制柄；先使用贝塞尔路径。");
        var a=V(EndPoint(_segments[index-1])); var b=Control(index,0); var c=V(EndPoint(s));
        var p=Vector2.Lerp(a,b,2f/3); var q=Vector2.Lerp(c,b,2f/3);
        _segments[index]=new('C',[p.X,p.Y,q.X,q.Y,c.X,c.Y]);
    }
}