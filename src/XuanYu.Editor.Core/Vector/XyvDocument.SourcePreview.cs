using System.Xml;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public string FormattedSource
    {
        get
        {
            using var text = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            using (var writer = XmlWriter.Create(text, new XmlWriterSettings
                { OmitXmlDeclaration = true, Indent = true, IndentChars = "  ", NewLineOnAttributes = false }))
                _state.Root.WriteTo(writer);
            return text.ToString();
        }
    }

    public static XyvDocument ParsePreview(string svg)
    {
        return new XyvDocument().CreateSourcePreview(svg);
    }

    public bool ApplyPreview(XyvDocument preview) =>
        !XNode.DeepEquals(preview._state.Root, _state.Root) && CommitState(preview._state);
}