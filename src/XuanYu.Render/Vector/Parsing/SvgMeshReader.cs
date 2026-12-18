using System.Numerics;
using System.Xml;
using System.Xml.Linq;

namespace XuanYu.Render;

public readonly record struct SvgViewBox(float X, float Y, float Width, float Height)
{
    public float CenterX => X + Width / 2;
    public float CenterY => Y + Height / 2;
    public float Extent => Math.Max(Width, Height);
}

public readonly record struct SvgLayerRange(int FirstVertex, int VertexCount);

public static class SvgMeshReader
{
    private static readonly XNamespace Ns = "http://www.w3.org/2000/svg";

    public static RenderMesh Read(string id, Stream source) => Read(id, source, out _);

    public static RenderMesh Read(string id, Stream source, out SvgViewBox viewBox)
    {
        using var reader = XmlReader.Create(source, new XmlReaderSettings
            { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var root = XDocument.Load(reader).Root;
        if (root is null) throw new InvalidDataException("缺少 SVG 根节点。");
        return ReadDocument(id, root, out viewBox)
            ?? throw new InvalidDataException("SVG 没有可绘制的图元。");
    }

    public static RenderMesh? ReadDocument(string id, XElement root, out SvgViewBox viewBox)
        => ReadDocument(id, root, out viewBox, null);

    public static RenderMesh? ReadDocument(string id, XElement root, out SvgViewBox viewBox,
        List<SvgLayerRange>? layers)
    {
        if (root.Name != Ns + "svg") throw new InvalidDataException("缺少 SVG 根节点。");
        viewBox = ReadViewBox((string?)root.Attribute("viewBox") ?? "");
        var mesh = new SvgMeshBuilder(new Vector2(viewBox.CenterX, viewBox.CenterY), viewBox.Extent);
        new SvgMeshTraversal(new SvgResources(root), viewBox, mesh).Visit(root, SvgPaint.Default, Matrix3x2.Identity, layers);
        return !root.Elements().Any(SvgMeshTraversal.IsLayer)
            ? null : mesh.Build(id);
    }

    public static SvgViewBox ReadViewBox(string value)
    {
        var box = SvgNumbers.Parse(value);
        if (box.Length != 4 || box[2] <= 0 || box[3] <= 0)
            throw new InvalidDataException("SVG 需要有效的 viewBox。");
        return new(box[0], box[1], box[2], box[3]);
    }

    public static float[] ReadNumbers(string value) => SvgNumbers.Parse(value);
    public static float ReadNumber(string value) => SvgNumbers.Value(value);
    public static Matrix3x2 ReadTransform(string? value) => SvgTransform.Read(value);

    public static Matrix3x2 RootTransform(XElement root) => ReadTransform(root);

    public static Matrix3x2 ReadTransform(XElement node) => SvgTransform.Read((string?)node.Attribute("transform"));

}