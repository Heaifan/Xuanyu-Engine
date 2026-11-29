using System.Numerics;

namespace XuanYu.Editor.Xyv;

public readonly record struct XyvPathHandle(int Segment,int Slot,XyvPoint Position,bool IsAnchor,bool IsVisible=true);

public sealed partial class XyvPath
{
    public IReadOnlyList<XyvPathHandle> Handles => _segments.SelectMany((s,i)=>
        Enumerable.Range(0,s.Op=='Z'?0:s.Op=='A'?1:s.Values.Length/2).Select(j=>
        {
            int slot=s.Op=='A'?5:j*2;
            bool anchor=slot==s.Values.Length-2;
            return new XyvPathHandle(i,slot,new(s.Values[slot],s.Values[slot+1]),anchor,HandleVisible(i,slot,anchor));
        })).ToArray();
    public void MoveHandle(int segment,int slot,XyvPoint p)
    {
        var s=_segments[segment];
        float dx=(float)p.X-s.Values[slot],dy=(float)p.Y-s.Values[slot+1];
        if(slot==s.Values.Length-2)
        {
            MoveClosedPartner(segment,dx,dy);
            if(s.Op=='C') Shift(s.Values,2,dx,dy);
            if(segment+1<_segments.Count && _segments[segment+1].Op=='C') Shift(_segments[segment+1].Values,0,dx,dy);
        }
        Shift(s.Values,slot,dx,dy);
        if(slot!=s.Values.Length-2) CoupleHandles(segment,slot);
    }
    private static void Shift(float[] values,int slot,float dx,float dy) { values[slot]+=dx; values[slot+1]+=dy; }
    public void Split(int segment)=>SplitAt(segment,.5);
    public void DeleteAnchor(int segment)
    {
        if(_segments[segment].Op=='Z') throw new InvalidOperationException("请选择锚点。");
        var (first,end,duplicate)=Subpath(segment);
        if(duplicate && segment==end-1) segment=first;
        int count=end-first-(duplicate?1:0);
        bool closed=end<_segments.Count && _segments[end].Op=='Z';
        if(count<=(closed?3:2)) throw new InvalidOperationException("至少保留开放路径两个、闭合路径三个锚点。");
        if(segment==first)
        {
            var next=EndPoint(_segments[first+1]);
            if(duplicate)
            {
                var last=_segments[end-1]; var old=EndPoint(last);
                float dx=(float)(next.X-old.X),dy=(float)(next.Y-old.Y);
                Shift(last.Values,last.Values.Length-2,dx,dy);
                if(last.Op=='C') Shift(last.Values,2,dx,dy);
            }
            _segments[first+1]=new('M',[(float)next.X,(float)next.Y]);
            _modes.Remove(first+1);
        }
        else
        {
            if(_segments[segment].Op=='C' && segment+1<end && _segments[segment+1].Op=='C')
                Array.Copy(_segments[segment].Values,_segments[segment+1].Values,2);
            else _modes.Remove(segment-1);
        }
        _modes.Remove(segment); _segments.RemoveAt(segment); ShiftModes(segment,-1);
    }
    private void MoveClosedPartner(int index,float dx,float dy)
    {
        int first=index;
        while(first>0 && _segments[first].Op!='M' && _segments[first-1].Op!='Z') first--;
        if(_segments[first].Op!='M') return;
        int end=first+1;
        while(end<_segments.Count && _segments[end].Op is not ('M' or 'Z')) end++;
        if(end>=_segments.Count || _segments[end].Op!='Z' || end-first<2) return;
        var a=_segments[first]; var b=_segments[end-1];
        if(a.Values[0]!=b.Values[^2] || a.Values[1]!=b.Values[^1]) return;
        if(index==first)
        {
            Shift(b.Values,b.Values.Length-2,dx,dy);
            if(b.Op=='C') Shift(b.Values,2,dx,dy);
        }
        else if(index==end-1)
        {
            Shift(a.Values,0,dx,dy);
            if(_segments[first+1].Op=='C') Shift(_segments[first+1].Values,0,dx,dy);
        }
    }
}