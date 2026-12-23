using System.Text;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public const string XylObjectExtension = ".xyobj";
    public IReadOnlyList<string> XylObjectFiles() => ProjectCatalog.Read(Project).Descendants()
        .Where(n => n.Kind == ProjectResourceKind.XylObject).Select(n => n.Path).ToArray();

    public string CreateXylObject(string name, XylExperimentObject item, string? parent = null)
    {
        name = ProjectFileFormats.CanonicalName(name.Trim());
        if (name.Length == 0 || name.Equals(XylObjectExtension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请输入对象资产文件名。", nameof(name));
        if (!name.EndsWith(XylObjectExtension, StringComparison.OrdinalIgnoreCase)) name += XylObjectExtension;
        string folder = parent ?? EnsureStarterFolder(EnsureBoundStarterFolder("Lab", FolderSystem.Xyl), "Objects");
        string target = Destination(folder, name);
        RequireVacant(target);
        _ = ResolveXylObject(item);
        string source = SerializeXylAsset(item with { Name = Path.GetFileNameWithoutExtension(target) });
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(source)), true);
        return target;
    }

    public (Guid AssetId, XylExperimentObject Object) OpenXylObject(string path)
    {
        string file = ResourcePath(path);
        if (ProjectResourceTypes.Classify(Path.GetFileName(file), false) != ProjectResourceKind.XylObject)
            throw new ArgumentException("请选择 XYL 对象资产。", nameof(path));
        var item = XylExperimentJson.DeserializeObject(File.ReadAllText(file));
        return (Register(file), ResolveXylObject(item with { Name = Path.GetFileNameWithoutExtension(file) }));
    }

    public string UpdateXylObject(Guid assetId, XylExperimentObject item)
    {
        var paths = XylObjectFiles().Where(path => ReadRegistered(path) == assetId).Take(2).ToArray();
        if (paths.Length != 1) throw new InvalidOperationException("对象资产已删除、格式已更改或身份重复，请另存为。");
        string path = ResourcePath(paths[0]);
        string name = ProjectResourcePaths.FolderName(item.Name);
        string target = Destination(Path.GetDirectoryName(path)!, name + Path.GetExtension(path));
        var existing = XylExperimentJson.DeserializeObject(File.ReadAllText(path));
        if (existing.XysTemplateId != item.XysTemplateId)
            throw new InvalidOperationException("不能通过对象编辑改变绑定来源。");
        _ = ResolveXylObject(item);
        string source = SerializeXylAsset(item with { Name = name });
        if (SamePath(path, target))
        {
            WriteXylSource(path, SerializeXylAsset(item with { Name = Path.GetFileNameWithoutExtension(path) }));
            return path;
        }
        return MoveEntry(path, target, source);
    }
}