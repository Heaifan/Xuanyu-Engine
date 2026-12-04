using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public int InsertAsset(VectorAssetLibrary library, Guid assetId, XyvPoint center, Guid? owner = null)
    {
        if (SymbolKind == SymbolDocumentKind.Composite) return AddReference(library, assetId, center, owner);
        var (path, source) = new ReferenceLoad(library, []).Read(assetId);
        var box = SvgMeshReader.ReadViewBox((string?)source.Attribute("viewBox") ?? "");
        if (!Matrix3x2.Invert(EffectiveMatrix(_state.Root), out var inverse))
            throw new InvalidOperationException("目标根变换不可逆。");
        Guid id = Guid.NewGuid();
        var group = ReferenceGeometry(source, "placed_" + id.ToString("N"));
        group.DescendantsAndSelf().Attributes(SourcePathAttribute).Remove();
        group.SetAttributeValue(IdentityAttribute, id.ToString("N"));
        group.AddFirst(new XElement(Ns + "title", Path.GetFileNameWithoutExtension(path)));
        SetMatrix(group, Matrix3x2.CreateTranslation((float)(center.X-box.CenterX), (float)(center.Y-box.CenterY)) * inverse);
        Edit(root => root.Add(group));
        return IndexOf(id);
    }
}