using System.Numerics;
using System.Xml.Linq;

namespace XuanYu.Render;

internal sealed class SvgMeshTraversal(SvgResources resources, SvgViewBox box, SvgMeshBuilder mesh)
{
    private static readonly XNamespace Ns = "http://www.w3.org/2000/svg";
    public static bool IsLayer(XElement node) => node.Name != Ns + "title" && node.Name != Ns + "desc" && node.Name != Ns + "defs";

    public void Visit(XElement node, SvgPaint inherited, Matrix3x2 parent, List<SvgLayerRange>? layers = null)
    {
        if (node.Name.Namespace != Ns) throw new InvalidDataException("不支持非 SVG 图元。");
        if (!IsLayer(node) || (string?)node.Attribute("display") == "none") return;
        string name = node.Name.LocalName;
        var paint = inherited.Apply(node);
        var transform = SvgTransform.Read((string?)node.Attribute("transform")) * parent;
        if(name=="use") transform=Matrix3x2.CreateTranslation(SvgNumbers.Value((string?)node.Attribute("x")??"0"),SvgNumbers.Value((string?)node.Attribute("y")??"0"))*transform;
        int start=mesh.VertexCount;
        if (name is "svg" or "g")
        {
            SvgPaint.CheckAttributes(node, name == "svg" ? "viewBox width height version" : "");
            if (name == "svg" && node.Parent is not null) throw new InvalidDataException("暂不支持嵌套 SVG。");
            RequireOpaqueGroup(paint);
            foreach (var child in node.Elements().Where(IsLayer))
            {
                int first = mesh.VertexCount; Visit(child, paint, transform); layers?.Add(new(first, mesh.VertexCount-first));
            }
        }
        else if (name == "use")
        {
            SvgPaint.CheckAttributes(node, "href x y"); RequireOpaqueGroup(paint);
            var target = resources.Enter((string?)node.Attribute("href") ?? "");
            try
            {
                if(target.Name.LocalName is not ("g" or "rect" or "circle" or "ellipse" or "line" or "path" or "polygon" or "polyline" or "use"))
                    throw new InvalidDataException("暂不支持此 use 引用类型。");
                Visit(target,paint,transform);
            } finally { resources.Leave(target); }
        }
        else Draw(node, paint, transform);
        if((string?)node.Attribute("clip-path") is { } clip && clip!="none")
        {
            if(layers is not null) throw new InvalidDataException("网格根裁剪暂不支持逐层范围。");
            var mask=SvgMeshClip.Mask(resources,box,clip,transform); mesh.ClipFrom(start,mask);
        }
    }

    private static void RequireOpaqueGroup(SvgPaint paint)
    {
        if (paint.Opacity != 1) throw new InvalidDataException("组透明度需要离屏合成，当前尚不支持。");
    }
    private void Draw(XElement node, SvgPaint paint, Matrix3x2 transform)
    {
        var contours = SvgShapes.Read(node);
        if (contours.Length == 0) return;
        mesh.Transform = transform;
        var fill = Resolve(paint.Fill, contours);
        var stroke = Resolve(paint.Stroke, contours);
        bool hasFill = fill.Color is not null && paint.FillOpacity > 0 && contours.Any(c => c.Points.Length >= 3);
        bool hasStroke = stroke.Color is not null && paint.StrokeOpacity > 0 && paint.StrokeWidth > 0;
        if (paint.Opacity != 1 && hasFill && hasStroke)
            throw new InvalidDataException("同时填充与描边的整体透明度需要离屏合成，当前尚不支持。");
        mesh.Opacity = paint.Opacity * paint.FillOpacity;
        mesh.Gradient = fill.Gradient;
        if (hasFill && mesh.Opacity > 0) mesh.Fill(contours, fill.Color!.Value, paint.EvenOdd);
        mesh.Opacity = paint.Opacity * paint.StrokeOpacity;
        mesh.Gradient = stroke.Gradient;
        if (hasStroke && mesh.Opacity > 0)
        {
            if((string?)node.Attribute("vector-effect")=="non-scaling-stroke")
            {
                if(stroke.Gradient is not null) throw new InvalidDataException("固定线宽暂只支持纯色描边。");
                mesh.Transform=Matrix3x2.Identity;
                foreach(var contour in contours) mesh.Stroke(contour with { Points=contour.Points.Select(p=>Vector2.Transform(p,transform)).ToArray() },stroke.Color!.Value,paint.StrokeWidth,paint.LineCap,paint.LineJoin,paint.MiterLimit);
            }
            else foreach (var contour in contours) mesh.Stroke(contour, stroke.Color!.Value, paint.StrokeWidth,paint.LineCap,paint.LineJoin,paint.MiterLimit);
        }
        mesh.Gradient = null;
    }

    private (Vector3? Color, SvgGradient? Gradient) Resolve(string paint, SvgContour[] contours)
    {
        paint = paint.Trim();
        if (!paint.StartsWith("url(", StringComparison.Ordinal)) return (SvgPaint.Color(paint), null);
        if (!paint.EndsWith(')')) throw new InvalidDataException("无效 SVG 绘制引用。");
        var node = resources.Resolve(paint[4..^1].Trim());
        return (Vector3.Zero, new SvgGradient(node, contours, box));
    }
}