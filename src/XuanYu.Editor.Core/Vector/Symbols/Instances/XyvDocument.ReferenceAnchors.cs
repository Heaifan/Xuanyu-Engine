using System.Numerics;
using System.Text.Json;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private const string ReferenceOffsetsAttribute="data-xya-node-offsets", SourcePathAttribute="data-xya-path-key";
    private sealed record AnchorOffset(string Path,string Topology,int Segment,int Slot,double X,double Y,bool Raw=false);
    private static string? SourcePathKey(XElement path) => path.Attribute(IdentityAttribute) is { } id ? id.Value : (string?)path.Attribute("id");
    private static string Topology(XyvPath path) => string.Concat(path.ToString().Split(' ').Where(t=>t.Length==1 && char.IsLetter(t[0])));
    private static AnchorOffset[] ReadOffsets(XElement node) => node.Attribute(ReferenceOffsetsAttribute) is { } a
        ? JsonSerializer.Deserialize<AnchorOffset[]>(a.Value) ?? [] : [];
    private static void ApplyReferenceOffsets(XElement source,XElement instance)
    {
        foreach(var offsets in ReadOffsets(instance).GroupBy(o=>o.Path))
        {
            var target=EditableNodes(source).SingleOrDefault(n=>n.Name==Ns+"path" && SourcePathKey(n)==offsets.Key)
                ?? throw new InvalidDataException("源路径已删除，请恢复实例节点。");
            var path=ReadPath(target);
            foreach(var offset in offsets)
            {
                if(Topology(path)!=offset.Topology) throw new InvalidDataException("源路径拓扑已修改，请恢复实例节点。");
                var h=path.Handles.Single(h=>h.Segment==offset.Segment && h.Slot==offset.Slot);
                if(offset.Raw) path.TranslateHandleRaw(h.Segment,h.Slot,offset.X,offset.Y);
                else path.MoveHandle(h.Segment,h.Slot,new(h.Position.X+offset.X,h.Position.Y+offset.Y));
            }
            WritePath(target,path);
        }
    }
    private void MoveReferenceAnchor(int index,int segment,int slot,XyvPoint position) => Edit(root=>
    {
        var instance=Node(root,index); var definition=CachedGeometry(root,instance);
        var entry=ReferencePaths(definition,instance).SingleOrDefault(p=>segment>=p.Start && segment<p.Start+p.Count)
            ?? throw new InvalidOperationException("请选择可编辑的静态源路径。");
        if(!Matrix3x2.Invert(entry.Matrix,out var inverse)) throw new InvalidOperationException("实例变换不可逆。");
        var local=Project(position,inverse); var path=entry.Path; var before=path.Handles.ToDictionary(h=>(h.Segment,h.Slot));
        var topology=Topology(path); path.MoveHandle(segment-entry.Start,slot,local);
        var offsets=ReadOffsets(instance).ToList();
        foreach(var h in path.Handles)
        {
            var old=before[(h.Segment,h.Slot)];
            double dx=h.Position.X-old.Position.X,dy=h.Position.Y-old.Position.Y;
            if(dx==0&&dy==0) continue;
            var prior=offsets.SingleOrDefault(o=>o.Raw&&o.Path==entry.Key&&o.Segment==h.Segment&&o.Slot==h.Slot);
            if(prior is not null) { dx+=prior.X; dy+=prior.Y; offsets.Remove(prior); }
            if(Math.Abs(dx)>1e-6||Math.Abs(dy)>1e-6) offsets.Add(new(entry.Key,topology,h.Segment,h.Slot,dx,dy,true));
        }
        string href=(string)instance.Attribute("href")!;
        if(root.Descendants().Attributes("href").Count(a=>a.Value==href)>1)
        {
            var fragment=new XElement(Ns+"svg",new XElement(definition)); RemapClipboardIds(fragment);
            definition=fragment.Elements().Single(); definition.Remove(); SetReferenceDefinition(root,definition);
            instance.SetAttributeValue("href","#"+(string)definition.Attribute("id")!);
        }
        var target=EditableNodes(definition).Single(n=>(string?)n.Attribute(SourcePathAttribute)==entry.Key);
        WritePath(target,path);
        instance.SetAttributeValue(ReferenceOffsetsAttribute,offsets.Count==0?null:JsonSerializer.Serialize(offsets));
    });
    public void ResetReferenceNodes(VectorAssetLibrary library,int index,Guid? owner=null) => Edit(root=>
    {
        RequireReference(root,index).SetAttributeValue(ReferenceOffsetsAttribute,null);
        ResolveReferences(root,new ReferenceLoad(library,owner is { } id?[id]:[]));
    });
}