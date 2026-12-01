using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private const string StrokeSpaceAttribute="data-xya-stroke-space", ClockAttribute="data-xya-clock";
    private XElement RequireReference(XElement root,int index)
    {
        var node=Node(root,index);
        if(ReadReference(node) is null) throw new InvalidOperationException("请选择资产引用图层。");
        return node;
    }
    public bool ReferenceFixedStroke(int index) => (string?)Node(_state.Root,index).Attribute(StrokeSpaceAttribute)=="document";
    public void SetReferenceStrokeSpace(VectorAssetLibrary library,IReadOnlyList<int> indices,bool fixedWidth,Guid? owner=null)
        => Edit(root=>
        {
            foreach(int index in indices) RequireReference(root,index).SetAttributeValue(StrokeSpaceAttribute,fixedWidth?"document":null);
            ResolveReferences(root,new ReferenceLoad(library,owner is { } id?[id]:[]));
        });
    public (double Speed,double Delay) ReferenceClock(int index) => ReadClock(Node(_state.Root,index));
    private static (double Speed,double Delay) ReadClock(XElement node)
    {
        var a=node.Attribute(ClockAttribute);
        if(a is null) return (1,0);
        var values=SvgMeshReader.ReadNumbers(a.Value); return (values[0],values[1]);
    }
    public void SetReferenceClock(VectorAssetLibrary library,int index,double speed,double delay,Guid? owner=null)
    {
        if(!double.IsFinite(speed)||speed<=0||!double.IsFinite(delay)||delay<0) throw new ArgumentException("倍速须为正数，延迟须非负。");
        Edit(root=>
        {
            var node=RequireReference(root,index);
            node.SetAttributeValue(ClockAttribute,speed==1&&delay==0?null:FormattableString.Invariant($"{speed:R} {delay:R}"));
            ResolveReferences(root,new ReferenceLoad(library,owner is { } id?[id]:[]));
        });
    }
    private static void ApplyReferenceClock(XElement source,XElement instance)
    {
        if(instance.Attribute(ClockAttribute) is null) return;
        var (speed,delay)=ReadClock(instance);
        string Seconds(double value)=>FormattableString.Invariant($"{value:R}s");
        foreach(var animation in source.Descendants().Where(XyvSvgAnimationReader.IsAnimation))
        {
            foreach(string name in new[]{"dur","repeatDur","min","max"})
                if(animation.Attribute(name) is { } a && a.Value!="indefinite")
                    a.Value=Seconds((XyvSvgAnimationReader.Seconds(a.Value)??throw new InvalidDataException("不支持此动画时长。"))/speed);
            string Remap(string value)
            {
                var rule=XyvTimingRule.Read(value);
                return string.Join(';',rule.Clocks.Select(t=>Seconds(delay+t/speed)).Concat(rule.Ends.Select(e=>e.Id+".end"+(e.Offset==0?"":"+"+Seconds(e.Offset/speed)))));
            }
            animation.SetAttributeValue("begin",Remap((string?)animation.Attribute("begin")??"0s"));
            if(animation.Attribute("end") is { } end && end.Value!="indefinite") end.Value=Remap(end.Value);
        }
    }
}