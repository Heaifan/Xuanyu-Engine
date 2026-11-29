using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    public void RunNodeKey(Key key)
    {
        if(!SpecialKey(key)) EditError?.Invoke("请先进入节点编辑并选中锚点。");
        Focus();
    }
    public void RunAnchorMode(XyvAnchorMode mode)
    {
        if(_tool!=XyvTool.Nodes || _activeHandle is not { IsAnchor:true } h || _selected<0)
        { EditError?.Invoke("请先进入节点编辑并选中锚点。"); return; }
        try
        {
            var source=GetEditSource?.Invoke(); if(source is null) return;
            var draft=source.CreateEditPreview(); draft.SetPathAnchorMode(_selected,h.Segment,mode);
            EditCommitted?.Invoke(draft,_selected);
            _activeHandle=draft.PathHandles(_selected).FirstOrDefault(x=>x.IsAnchor && x.Segment==h.Segment);
            InvalidateVisual(); Focus();
        }
        catch(Exception error) { EditError?.Invoke(error.Message); }
    }
    private (int Segment,double Fraction,char Kind)? FindSegment(XyvDocument doc,int index,Point p)
    {
        double best=64; (int Segment,double Fraction,char Kind)? hit=null;
        foreach(var curve in doc.PathCurves(index))
        {
            double Distance(double t)
            {
                var v=curve.Evaluate(t); var screen=Project(v.X,v.Y);
                double x=screen.X-p.X,y=screen.Y-p.Y; return x*x+y*y;
            }
            const int steps=32; int nearest=0; double d=Distance(0);
            for(int i=1;i<=steps;i++)
            { double v=Distance((double)i/steps); if(v<d) { d=v; nearest=i; } }
            double lo=Math.Max(0,(nearest-1d)/steps),hi=Math.Min(1,(nearest+1d)/steps);
            for(int i=0;i<18;i++)
            {
                double a=(2*lo+hi)/3,b=(lo+2*hi)/3;
                if(Distance(a)<Distance(b)) hi=b; else lo=a;
            }
            double t=(lo+hi)/2; d=Distance(t);
            if(t>.001 && t<.999 && d<best) { best=d; hit=(curve.Index,t,curve.Kind); }
        }
        return hit;
    }
}