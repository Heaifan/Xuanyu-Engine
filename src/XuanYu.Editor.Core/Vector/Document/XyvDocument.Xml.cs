using System.Xml;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static XmlReaderSettings ReaderSettings() => new()
        { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true };

    private static XElement ReadRoot(XmlReader reader) =>
        XDocument.Load(reader).Root ?? throw new InvalidDataException("缺少 SVG 根节点。");

    public static bool IsLayerElement(XElement e) => !XyvSvgAnimationReader.IsAnimation(e) &&
        (e.Name.Namespace != Ns || e.Name.LocalName is not
        ("title" or "desc" or "defs" or "linearGradient" or "radialGradient" or "pattern" or "clipPath" or "filter"));
    private IEnumerable<XElement> Nodes(XElement root) => _compileVisual is null
        ? root.Elements().Where(IsLayerElement) : EditableNodes(root);
    private XElement Node(XElement root, int index) => Nodes(root).ElementAt(index);
}