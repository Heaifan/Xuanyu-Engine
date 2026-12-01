using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public interface IXyvVisual
{
    SvgViewBox ViewBox { get; }
    bool HasDrawable { get; }
    XyvBounds? LayerBounds(int index);
    XyvSelectionFrame? SelectionFrame(int index);
    int PickLayer(XyvPoint point);
}

public sealed partial class XyvDocument
{
    private readonly Func<XElement, IXyvVisual>? _compileVisual;
    public XyvDocument() { }
    public XyvDocument(Func<XElement, IXyvVisual> compileVisual) => _compileVisual = compileVisual;
    public IXyvVisual? Visual => _state.Visual;
    public bool HasDrawable => Visual?.HasDrawable ?? Mesh is not null;

    private XElement EmptyRoot() => new(Ns + "svg", new XAttribute("xmlns", Ns.NamespaceName),
        _state.Root.Attributes().Where(a => a.Name.LocalName is "viewBox" or "width" or "height" or SymbolKindAttribute).Select(a => new XAttribute(a)));
    public bool Clear() => Commit(EmptyRoot());
    public XyvDocument CreateSourcePreview(string svg)
    {
        var preview = CreateEditPreview();
        preview.ApplySource(svg);
        preview._undo.Clear();
        return preview;
    }
}