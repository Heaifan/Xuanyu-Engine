using System.Numerics;

namespace XuanYu.Editor.Xyv;

public enum XyvAnchorMode { Straight, Smooth, Curve, SingleIncoming, SingleOutgoing }

public sealed partial class XyvPath
{
    private readonly Dictionary<int,XyvAnchorMode> _modes=[];
    public string? AnchorModes => _modes.Count==0?null:string.Join(';',_modes.OrderBy(x=>x.Key).Select(x=>$"{x.Key}:{x.Value}"));
    public void ReadAnchorModes(string? text)
    {
        foreach(var entry in (text??"").Split(';',StringSplitOptions.RemoveEmptyEntries))
        {
            var p=entry.Split(':');
            if(p.Length==2 && int.TryParse(p[0],out int i) && i>=0 && i<_segments.Count && _segments[i].Op!='Z' &&
                Enum.TryParse<XyvAnchorMode>(p[1],out var mode) && Enum.IsDefined(mode)) _modes[i]=mode;
        }
    }
    private void ShiftModes(int index,int delta)
    {
        var affected=_modes.Where(x=>x.Key>=index).ToArray();
        foreach(var entry in affected) _modes.Remove(entry.Key);
        foreach(var entry in affected) _modes[entry.Key+delta]=entry.Value;
    }
    public void SetAnchorMode(int index,XyvAnchorMode mode)
    {
        index=CanonicalAnchor(index);
        if(mode!=XyvAnchorMode.Straight) MaterializeClose(index);
        var (incoming,outgoing)=Adjacent(index);
        if(mode==XyvAnchorMode.SingleIncoming && incoming<0 || mode==XyvAnchorMode.SingleOutgoing && outgoing<0)
            throw new InvalidOperationException("该端点没有对应方向的线段，请选择另一侧控制柄。");
        if(incoming>=0 && _segments[incoming].Op=='A' || outgoing>=0 && _segments[outgoing].Op=='A')
            throw new InvalidOperationException("圆弧节点暂不支持控制柄类型修改。");
        if(incoming>=0 && (mode!=XyvAnchorMode.Straight || _segments[incoming].Op=='Q')) MakeCubic(incoming);
        if(outgoing>=0 && (mode!=XyvAnchorMode.Straight || _segments[outgoing].Op=='Q')) MakeCubic(outgoing);
        var p=V(EndPoint(_segments[index]));
        var a=incoming>=0 && _segments[incoming].Op=='C'?Control(incoming,2)-p:Vector2.Zero;
        var b=outgoing>=0 && _segments[outgoing].Op=='C'?Control(outgoing,0)-p:Vector2.Zero;
        var left=incoming>=0?V(Curves.Single(c=>c.Index==incoming).Start):p;
        var right=outgoing>=0?V(EndPoint(_segments[outgoing])):p;
        if(mode==XyvAnchorMode.Straight) { a=b=Vector2.Zero; }
        else
        {
            if(a==Vector2.Zero) a=(left-p)/3;
            if(b==Vector2.Zero) b=(right-p)/3;
            if(mode==XyvAnchorMode.Smooth)
            {
                var axis=b!=Vector2.Zero?b:-a;
                if(axis!=Vector2.Zero) { axis=Vector2.Normalize(axis); a=-axis*a.Length(); b=axis*b.Length(); }
            }
            if(mode==XyvAnchorMode.SingleIncoming) b=Vector2.Zero;
            if(mode==XyvAnchorMode.SingleOutgoing) a=Vector2.Zero;
        }
        if(incoming>=0 && _segments[incoming].Op=='C') WriteControl(incoming,2,p+a);
        if(outgoing>=0 && _segments[outgoing].Op=='C') WriteControl(outgoing,0,p+b);
        _modes[index]=mode;
    }
    private Vector2 Control(int i,int slot)=>new(_segments[i].Values[slot],_segments[i].Values[slot+1]);
    private void WriteControl(int i,int slot,Vector2 p) { _segments[i].Values[slot]=p.X; _segments[i].Values[slot+1]=p.Y; }
    private void CoupleHandles(int segment,int slot)
    {
        if(_segments[segment].Op!='C') return;
        int index=CanonicalAnchor(slot==0?segment-1:segment);
        if(!_modes.TryGetValue(index,out var mode) || mode!=XyvAnchorMode.Smooth) return;
        var (incoming,outgoing)=Adjacent(index);
        int other=slot==0?incoming:outgoing, otherSlot=slot==0?2:0;
        if(other<0 || _segments[other].Op!='C') return;
        var p=V(EndPoint(_segments[index])); var direction=Control(segment,slot)-p;
        if(direction!=Vector2.Zero) WriteControl(other,otherSlot,p-Vector2.Normalize(direction)*(Control(other,otherSlot)-p).Length());
    }
    private bool HandleVisible(int segment,int slot,bool anchor)
    {
        if(anchor) return CanonicalAnchor(segment)==segment;
        if(_segments[segment].Op!='C') return true;
        int index=CanonicalAnchor(slot==0?segment-1:segment);
        return !_modes.TryGetValue(index,out var mode) || (mode!=XyvAnchorMode.Straight &&
            (slot==0?mode!=XyvAnchorMode.SingleIncoming:mode!=XyvAnchorMode.SingleOutgoing));
    }
}