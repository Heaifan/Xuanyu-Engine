using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public XyvDocument ExtractAssetSelection(IEnumerable<int> indices)
    {
        var root = XElement.Parse(CopyLayers(indices));
        var kind = ReadReferences(root).Length > 0 ? SymbolDocumentKind.Composite : SymbolDocumentKind.Primitive;
        SetAssetKind(root, kind);
        var copy = CreateEditPreview();
        copy._state = copy.Compile(root, allowEmpty: true);
        return copy;
    }

    public XyvDocument ExtractVisibleAsset()
    {
        var root=new XElement(_state.Root);
        foreach(var node in EditableNodes(root).Where(n=>(string?)n.Attribute("display")=="none").ToArray()) node.Remove();
        var kind=ReadReferences(root).Length>0?SymbolDocumentKind.Composite:SymbolDocumentKind.Primitive;
        SetAssetKind(root,kind); var copy=CreateEditPreview();
        copy._state=copy.Compile(root,allowEmpty:true); return copy;
    }

    public XyvDocument WithAssetKind(SymbolDocumentKind kind)
    {
        if (kind != SymbolDocumentKind.Composite && ReferenceIds.Count > 0)
            throw new InvalidOperationException("包含资产引用，请保存为复合符号，或先解除引用。");
        var copy = CreateExportPreview();
        copy.Edit(root => SetAssetKind(root, kind));
        copy._detachedPreview=false; return copy;
    }

    private static void SetAssetKind(XElement root, SymbolDocumentKind kind) =>
        root.SetAttributeValue(SymbolKindAttribute, kind switch
        {
            SymbolDocumentKind.None => null,
            SymbolDocumentKind.Primitive => "primitive",
            SymbolDocumentKind.Composite => "composite",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        });
}