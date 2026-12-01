namespace XuanYu.Editor.Xyv;

public sealed partial class VectorAssetLibrary
{
    public IReadOnlyList<string> ReferencingAssets(Guid id) => Search("")
        .Where(path=>XyvDocument.ReadReferences(XyvDocument.ReadAssetRoot(path)).Contains(id)).ToArray();

    public XyvDocument ResolveForSave(XyvDocument document,Guid? owner = null)
    {
        if (document.ReferenceIds.Count == 0) return document;
        var copy = document.CreateEditPreview();
        copy.RefreshReferences(this,owner);
        return copy;
    }
}