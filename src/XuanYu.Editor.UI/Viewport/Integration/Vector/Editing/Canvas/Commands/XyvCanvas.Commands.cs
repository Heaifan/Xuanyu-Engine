using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    public event Action? ConvertPathRequested, DeleteObjectRequested;
    public event Action<string>? LayerMenuRequested;

    public XyvDocument CreateCenteredShape(XyvDocument source, XyvTool tool)
    {
        var box=source.ViewBox;
        double span=Math.Min(Math.Min(box.Width,box.Height)*.6,120/_camera.Scale);
        var c=_camera.Center;
        c=new(Math.Clamp(c.X,box.X+span/2,box.X+box.Width-span/2),
            Math.Clamp(c.Y,box.Y+span/2,box.Y+box.Height-span/2));
        var a=new XyvPoint(c.X-span/2,c.Y-span*.35);
        var b=new XyvPoint(c.X+span/2,c.Y+span*.35);
        if(tool==XyvTool.Circle) { a=c; b=new(c.X+span/2,c.Y); }
        if(SnapEnabled) { double step=_camera.MajorGridStep/5; a=XyvSnap.Grid(a,step); b=XyvSnap.Grid(b,step); }
        return XyvObjectGesture.Preview(source,tool,-1,a,b);
    }

    private bool OpenObjectMenu(Point p)
    {
        var doc=GetEditSource?.Invoke();
        if(doc is null) return false;
        var handle=_tool==XyvTool.Nodes && _selected>=0 ? HitPathHandle(doc,p) : null;
        if(handle is { IsAnchor:true }) _activeHandle=handle;
        else
        {
            int hit=_selected>=0 && FindSegment(doc,_selected,p) is not null?_selected:PickPreviewLayer(doc, DocumentAt(p));
            if(hit<0) return false;
            if(_selected<0 || !IsWithin(doc,hit,_selected) || _tool==XyvTool.Nodes && doc.Tree[_selected].Kind!="path")
            { SetSelection(hit); SelectionChanged?.Invoke(hit); }
            _activeHandle=null;
        }
        var menu=LeftMenuStyle.Create();
        void Add(string label,Action action)
        {
            var item=new MenuItem { Header=label };
            item.Click+=(_,_)=>action(); menu.Items.Add(item);
        }
        var kind=doc.Tree[_selected].Kind;
        if(kind is "rect" or "circle" or "ellipse" or "line" or "polygon" or "polyline")
            Add("转换为路径",()=>ConvertPathRequested?.Invoke());
        if(kind=="path")
        {
            Add("编辑节点",()=>{ SetTool(XyvTool.Nodes); Focus(); });
            if(handle is not { IsAnchor:true } && FindSegment(doc,_selected,p) is { } line)
            {
                Add("添加节点",()=>EditLine(doc,line.Segment,line.Fraction,false));
                if(line.Kind=='L') Add("转贝塞尔曲线",()=>EditLine(doc,line.Segment,line.Fraction,true));
            }
        }
        if(handle is { IsAnchor:true } anchor)
        {
            void Node(string label,Key key)=>Add(label,()=>{ Focus(); _activeHandle=anchor; SpecialKey(key); });
            Node("添加节点（细分入边）",Key.Insert); Node("删除节点",Key.Delete);
            void Mode(string label,XyvAnchorMode mode)=>Add(label,()=>{ Focus(); _activeHandle=anchor; RunAnchorMode(mode); });
            Mode("直 · 尖角节点",XyvAnchorMode.Straight); Mode("平 · 平滑节点",XyvAnchorMode.Smooth);
            Mode("弯 · 独立控制柄",XyvAnchorMode.Curve);
            Mode("单控制柄 · 入侧",XyvAnchorMode.SingleIncoming); Mode("单控制柄 · 出侧",XyvAnchorMode.SingleOutgoing);
        }
        Add("设置轴心",()=>{ SetTool(XyvTool.Pivot); Focus(); });
        Add("重命名",()=>LayerMenuRequested?.Invoke("rename"));
        Add("复制",()=>LayerMenuRequested?.Invoke("copy")); Add("剪切",()=>LayerMenuRequested?.Invoke("cut"));
        Add("粘贴",()=>LayerMenuRequested?.Invoke("paste"));
        Add("置于顶层",()=>LayerMenuRequested?.Invoke("top")); Add("置于底层",()=>LayerMenuRequested?.Invoke("bottom"));
        Add("上移一层",()=>LayerMenuRequested?.Invoke("up")); Add("下移一层",()=>LayerMenuRequested?.Invoke("down"));
        Add("删除图形",()=>DeleteObjectRequested?.Invoke());
        menu.Open(this); InvalidateVisual(); return true;
    }
    private void EditLine(XyvDocument source,int segment,double fraction,bool curve)
    {
        try
        {
            var draft=source.CreateEditPreview();
            if(curve) draft.CurveLine(_selected,segment); else draft.SplitPathAt(_selected,segment,fraction);
            EditCommitted?.Invoke(draft,_selected); SetTool(XyvTool.Nodes);
            if(!curve) _activeHandle=draft.PathHandles(_selected).Single(h=>h.IsAnchor && h.Segment==segment);
            InvalidateVisual(); Focus();
        }
        catch(Exception error) { EditError?.Invoke(error.Message); }
    }
}