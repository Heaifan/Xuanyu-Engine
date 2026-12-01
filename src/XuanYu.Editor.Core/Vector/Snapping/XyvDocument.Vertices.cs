using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public IReadOnlyList<XyvPoint> GeometryVertices(int index)
    {
        var node = Node(_state.Root, index);
        var matrix = EffectiveMatrix(node) * ParentMatrix(node);
        if (node.Name == Ns + "use")
        {
            var ids = _state.Root.DescendantsAndSelf().Where(n => n.Attribute("id") is not null)
                .ToDictionary(n => (string)n.Attribute("id")!);
            return ReferencedVertices(node, matrix, ids).Distinct().ToArray();
        }
        return PrimitiveVertices(node, matrix).Distinct().ToArray();
    }

    private IEnumerable<XyvPoint> ReferencedVertices(XElement node, Matrix3x2 matrix,
        IReadOnlyDictionary<string, XElement> ids)
    {
        if ((string?)node.Attribute("display") == "none") yield break;
        if (node.Name == Ns + "use")
        {
            string href = (string?)node.Attribute("href") ?? "";
            if (!href.StartsWith('#') || !ids.TryGetValue(href[1..], out var target)) yield break;
            float x = SvgMeshReader.ReadNumber((string?)node.Attribute("x") ?? "0");
            float y = SvgMeshReader.ReadNumber((string?)node.Attribute("y") ?? "0");
            foreach (var p in ReferencedVertices(target, EffectiveMatrix(target) * Matrix3x2.CreateTranslation(x,y) * matrix, ids)) yield return p;
        }
        else if (node.Name == Ns + "g")
        {
            foreach (var child in node.Elements().Where(IsLayerElement))
                foreach (var p in ReferencedVertices(child, EffectiveMatrix(child) * matrix, ids)) yield return p;
        }
        else foreach (var p in PrimitiveVertices(node, matrix)) yield return p;
    }

    private static IEnumerable<XyvPoint> PrimitiveVertices(XElement node, Matrix3x2 matrix)
    {
        if (node.Name.Namespace != Ns) return [];
        if (node.Name.LocalName is "circle" or "ellipse")
        {
            double N(string key, double fallback = 0) => node.Attribute(key) is { } a
                ? SvgMeshReader.ReadNumber(a.Value) : fallback;
            double x = N("cx"), y = N("cy"), rx = N("rx", N("r")), ry = N("ry", N("r"));
            XyvPoint[] points = [new(x-rx,y), new(x+rx,y), new(x,y-ry), new(x,y+ry)];
            return points.Select(p => Project(p, matrix));
        }
        if (node.Name.LocalName is not ("path" or "rect" or "line" or "polygon" or "polyline")) return [];
        var path = node.Name.LocalName == "path" ? ReadPath(node) : XyvPath.Parse(ShapePath(node).Data);
        return path.Handles.Where(h => h.IsAnchor).Select(h => Project(h.Position, matrix));
    }

    public IReadOnlyList<XyvPoint> AlignmentPoints(int index)
    {
        var vertices = GeometryVertices(index);
        if (LayerBounds(index) is not { } b) return vertices;
        var c = b.Center;
        return vertices.Concat(new XyvPoint[] { c, new(b.Left,c.Y), new(b.Right,c.Y),
            new(c.X,b.Top), new(c.X,b.Bottom) }).Distinct().ToArray();
    }

    public IReadOnlyList<XyvPoint> SnapVertices(int excludedLayer = -1, XyvPoint? excludedPoint = null)
    {
        var tree = Tree;
        var vertices = new List<XyvPoint>();
        foreach (var item in tree)
        {
            if (LayerBounds(item.Index) is null) continue;
            bool visible = true;
            for (int i = item.Index; i >= 0; i = tree[i].Parent)
            {
                if (!tree[i].Visible || (i == excludedLayer && excludedPoint is null)) { visible = false; break; }
            }
            if (!visible) continue;
            vertices.AddRange(GeometryVertices(item.Index).Where(p => item.Index != excludedLayer || p != excludedPoint));
        }
        return vertices;
    }
}