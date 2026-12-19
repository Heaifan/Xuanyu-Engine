using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public XysPackage AssembleXysTemplate(Guid templateId) =>
        XysAssetAssembler.Assemble(templateId, ResolveXysDocument);

    private XysAssetDocument? ResolveXysDocument(Guid id)
    {
        var asset = ResolveAsset(id);
        if (asset is null) return null;
        if (!Path.GetExtension(asset.SourcePath).Equals(XysAssetDocument.Extension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"引用不是 XYS 独立资产：{id:D}");
        return ReadXysAsset(asset.SourcePath);
    }
}