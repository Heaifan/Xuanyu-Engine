using System.Numerics;
using System.Xml;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public int AppendSourceLayer(string svg, XyvPoint? center = null)
    {
        if (SymbolKind == SymbolDocumentKind.Composite)
            throw new InvalidOperationException("组合只接受资产引用，请先将外部 SVG 导入元素库，再拖入组合。");
        using var input = new StringReader(svg);
        using var reader = XmlReader.Create(input, ReaderSettings());
        var source = ReadRoot(reader);
        if (source.Name != Ns + "svg" || !source.Elements().Any(IsLayerElement))
            throw new InvalidDataException("请输入含可编辑图层的完整 SVG。");
        if (ReadReferences(source).Length != 0)
            throw new InvalidOperationException("引用式资产请通过资产库打开，不要作为元素源码导入。");
        var box = SvgMeshReader.ReadViewBox((string?)source.Attribute("viewBox") ?? "");
        XyvSvgAnimationReader.Read(source);
        var content = new XElement(Ns + "g", source.Attributes().Where(a => a.Name.LocalName is not
            ("viewBox" or "width" or "height" or "version" or SymbolKindAttribute)), source.Elements());
        foreach (var (name, value) in new[] { ("fill", "black"), ("stroke", "none"), ("stroke-width", "1") })
            if (content.Attribute(name) is null) content.SetAttributeValue(name, value);
        var fragment = new XElement(Ns + "svg", content);
        RemapClipboardIds(fragment);
        if (!Matrix3x2.Invert(EffectiveMatrix(_state.Root), out var inverse))
            throw new InvalidOperationException("目标根变换不可逆。");
        var at = center ?? new XyvPoint(ViewBox.CenterX, ViewBox.CenterY);
        var delta = Matrix3x2.CreateTranslation((float)(at.X - box.CenterX), (float)(at.Y - box.CenterY)) * inverse;
        var id = Guid.NewGuid();
        var label = (string?)source.Attribute("aria-label") ?? (string?)source.Element(Ns + "title") ?? "SVG 图层";
        var layer = new XElement(Ns + "g", new XAttribute(IdentityAttribute, id.ToString("N")),
            new XElement(Ns + "title", label), content);
        // 外层只承担放置变换，避免覆盖源 SVG 内部的 transform 动画。
        SetMatrix(layer, delta);
        Edit(root => root.Add(layer));
        return IndexOf(id);
    }
}