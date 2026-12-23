using System.Text;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string CreateXysAsset(string parent, string name, XysAssetDocument document)
    {
        name = name.Trim();
        if (name.Length == 0 || name.Equals(XysAssetDocument.Extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请输入资产名称。", nameof(name));
        if (!name.EndsWith(XysAssetDocument.Extension, StringComparison.OrdinalIgnoreCase))
            name += XysAssetDocument.Extension;
        string target = Destination(parent, name);
        RequireVacant(target);
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(document.ToJson())), true);
        return target;
    }

    public XysAssetDocument ReadXysAsset(string path) => XysAssetDocument.Load(XysAssetPath(path));

    public string UpdateXysAsset(Guid id, XysAssetDocument document)
    {
        var asset = ResolveAsset(id) ?? throw new InvalidOperationException("独立资产已删除或移出项目。");
        string path = XysAssetPath(asset.SourcePath);
        var current = XysAssetDocument.Load(path);
        if (current.Kind != document.Kind || current.Id != document.Id)
            throw new InvalidOperationException("保存不能改变资产类别或定义 ID。");
        document.Save(path);
        return path;
    }

    public (Guid Id, XysAssetEditDocument Document) OpenXysAsset(string path)
    {
        string file = XysAssetPath(path);
        var document = new XysAssetEditDocument(XysAssetDocument.Load(file));
        return (Register(file), document);
    }

    public string SaveXysAsset(Guid id, XysAssetEditDocument document)
    {
        string path = UpdateXysAsset(id, document.Asset);
        document.MarkSaved();
        return path;
    }

    private string XysAssetPath(string path)
    {
        string file = ResourcePath(path);
        if (!Path.GetExtension(file).Equals(XysAssetDocument.Extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择 XYS 独立资产。", nameof(path));
        return file;
    }
}