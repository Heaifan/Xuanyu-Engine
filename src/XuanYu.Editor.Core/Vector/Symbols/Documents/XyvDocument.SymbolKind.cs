using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public enum SymbolDocumentKind { None, Primitive, Composite }

public sealed partial class XyvDocument
{
    private const string SymbolKindAttribute = "data-xya-symbol";
    public const float A4LandscapeWidth = 297, A4LandscapeHeight = 210;

    public SymbolDocumentKind SymbolKind => (string?)_state.Root.Attribute(SymbolKindAttribute) switch
    {
        "primitive" => SymbolDocumentKind.Primitive,
        "composite" => SymbolDocumentKind.Composite,
        _ => SymbolDocumentKind.None
    };

    public static XyvDocument CreateBlank(Func<XElement, IXyvVisual>? compileVisual = null) =>
        CreateBlankDocument(SymbolDocumentKind.None, compileVisual);

    public static XyvDocument CreateSymbol(SymbolDocumentKind kind,
        Func<XElement, IXyvVisual>? compileVisual = null)
    {
        if (kind is not (SymbolDocumentKind.Primitive or SymbolDocumentKind.Composite))
            throw new ArgumentOutOfRangeException(nameof(kind));
        return CreateBlankDocument(kind, compileVisual);
    }

    private static XyvDocument CreateBlankDocument(SymbolDocumentKind kind, Func<XElement, IXyvVisual>? compileVisual)
    {
        var document = compileVisual is null ? new XyvDocument() : new XyvDocument(compileVisual);
        var root = new XElement(Ns + "svg", new XAttribute("xmlns", Ns.NamespaceName),
            new XAttribute("viewBox", FormattableString.Invariant($"0 0 {A4LandscapeWidth} {A4LandscapeHeight}")),
            new XAttribute("width", A4LandscapeWidth), new XAttribute("height", A4LandscapeHeight));
        SetAssetKind(root, kind);
        document._state = document.Compile(root, allowEmpty: true);
        return document;
    }
}