using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static XyvPath ReadPath(XElement node)
    {
        var path=XyvPath.Parse((string?)node.Attribute("d")??"");
        path.ReadAnchorModes((string?)node.Attribute("data-xyv-anchor-modes")); return path;
    }
    private static void WritePath(XElement node,XyvPath path)
    {
        node.SetAttributeValue("d",path.ToString()); node.SetAttributeValue("data-xyv-anchor-modes",path.AnchorModes);
    }
    public IReadOnlyList<XyvPathHandle> PathHandles(int index)
    {
        var node=Node(_state.Root,index);
        if(ReadReference(node) is not null) return ReferenceHandles(node);
        if(node.Name!=Ns+"path") return [];
        var matrix=EffectiveMatrix(node)*ParentMatrix(node);
        return ReadPath(node).Handles.Select(h=>h with { Position=Project(h.Position,matrix) }).ToArray();
    }
    public void MovePathHandle(int index,int segment,int slot,XyvPoint position)
    {
        if(ReferenceId(index) is not null) { MoveReferenceAnchor(index,segment,slot,position); return; }
        Edit(root=>
        {
            var node=Node(root,index); var path=ReadPath(node); var local=ToLocal(node,position);
            if(path.Handles.First(h=>h.Segment==segment && h.Slot==slot).Position==local) return;
            path.MoveHandle(segment,slot,local); WritePath(node,path);
        });
    }
    public void SetPathAnchorMode(int index,int segment,bool smooth) => ChangePath(index,p=>p.SetAnchorMode(segment,smooth));
    public void SetPathAnchorMode(int index,int segment,XyvAnchorMode mode)=>ChangePath(index,p=>p.SetAnchorMode(segment,mode));
    public void SplitPathAt(int index,int segment,double fraction)=>ChangePath(index,p=>p.SplitAt(segment,fraction));
    public void SplitPath(int index,int segment) => ChangePath(index,p=>p.Split(segment));
    public void DeletePathAnchor(int index,int segment) => ChangePath(index,p=>p.DeleteAnchor(segment));
    private void ChangePath(int index,Action<XyvPath> action) => Edit(root=>
    {
        var node=Node(root,index);
        if(ReadReference(node) is not null) throw new InvalidOperationException("引用实例不允许修改路径拓扑，请编辑源元素。");
        var path=ReadPath(node); action(path); WritePath(node,path);
    });
    public void AddPath(string data,bool closed) => Edit(root=>
    {
        var node=new XElement(Ns+"path",new XAttribute("d",XyvPath.Parse(data).ToString()),
            new XAttribute("fill",closed?"#2078da":"none"),new XAttribute("stroke","#26374a"),new XAttribute("stroke-width",1));
        var parent=SvgMeshReader.RootTransform(root);
        if(!System.Numerics.Matrix3x2.Invert(parent,out var inverse)) throw new InvalidOperationException("根变换不可逆。");
        SetMatrix(node,inverse); root.Add(node);
    });
    public void ConvertToPath(int index) => Edit(root=>
    {
        var node=Node(root,index);
        if(node.Name==Ns+"path") return;
        var (data,attributes)=ShapePath(node);
        if (node.Name == Ns+"line") node.SetAttributeValue("fill","none");
        node.Name=Ns+"path";
        foreach(var name in attributes.Split(' ')) node.SetAttributeValue(name,null);
        node.SetAttributeValue("d",data);
    });
    public IReadOnlyList<(int Segment,XyvPoint Start,XyvPoint End)> PathLines(int index)
    {
        var node=Node(_state.Root,index);
        if(ReadReference(node) is not null) return ReferenceLines(node);
        if(node.Name!=Ns+"path") return [];
        var matrix=EffectiveMatrix(node)*ParentMatrix(node);
        return ReadPath(node).LineSegments.Select(l=>(l.Segment,Project(l.Start,matrix),Project(l.End,matrix))).ToArray();
    }
    public void InsertLineAnchor(int index,int segment,double fraction)=>ChangePath(index,p=>p.SplitLine(segment,fraction));
    public void CurveLine(int index,int segment)=>ChangePath(index,p=>p.ConvertLineToCubic(segment));
    public IReadOnlyList<XyvCurveSegment> PathCurves(int index)
    {
        var node=Node(_state.Root,index);
        if(ReadReference(node) is not null) return ReferenceCurves(node);
        if(node.Name!=Ns+"path") return [];
        var m=EffectiveMatrix(node)*ParentMatrix(node);
        return ReadPath(node).Curves.Select(c=>c with { Start=Project(c.Start,m),End=Project(c.End,m),
            Control1=Project(c.Control1,m),Control2=Project(c.Control2,m) }).ToArray();
    }
}