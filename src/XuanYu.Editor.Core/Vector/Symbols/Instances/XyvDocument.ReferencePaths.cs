using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private sealed record ReferencePathEntry(string Key,int Start,int Count,XyvPath Path,Matrix3x2 Matrix);
    private static IEnumerable<ReferencePathEntry> ReferencePaths(XElement definition,XElement instance)
    {
        if(definition.Descendants().Any(XyvSvgAnimationReader.IsAnimation) || EditableNodes(definition).Any(n=>n.Name==Ns+"use")) yield break;
        int start=0;
        foreach(var node in EditableNodes(definition).Where(n=>n.Name==Ns+"path" && n.Attribute(SourcePathAttribute) is not null))
        {
            var path=ReadPath(node); int count=Topology(path).Length;
            var matrix=EffectiveMatrix(node);
            foreach(var parent in node.Ancestors()) { matrix*=EffectiveMatrix(parent); if(ReferenceEquals(parent,definition)) break; }
            matrix*=UseMatrix(instance)*ParentMatrix(instance);
            yield return new((string)node.Attribute(SourcePathAttribute)!,start,count,path,matrix);
            start+=count;
        }
    }
    private IEnumerable<ReferencePathEntry> ReferencePaths(XElement instance) => ReferencePaths(CachedGeometry(_state.Root,instance),instance);
    private IReadOnlyList<XyvPathHandle> ReferenceHandles(XElement instance) => ReferencePaths(instance)
        .SelectMany(p=>p.Path.Handles.Select(h=>h with { Segment=h.Segment+p.Start, Position=Project(h.Position,p.Matrix) })).ToArray();
    private IReadOnlyList<(int Segment,XyvPoint Start,XyvPoint End)> ReferenceLines(XElement instance) => ReferencePaths(instance)
        .SelectMany(p=>p.Path.LineSegments.Select(l=>(l.Segment+p.Start,Project(l.Start,p.Matrix),Project(l.End,p.Matrix)))).ToArray();
    private IReadOnlyList<XyvCurveSegment> ReferenceCurves(XElement instance) => ReferencePaths(instance)
        .SelectMany(p=>p.Path.Curves.Select(c=>c with { Index=c.Index+p.Start, Start=Project(c.Start,p.Matrix),End=Project(c.End,p.Matrix),
            Control1=Project(c.Control1,p.Matrix),Control2=Project(c.Control2,p.Matrix) })).ToArray();
}