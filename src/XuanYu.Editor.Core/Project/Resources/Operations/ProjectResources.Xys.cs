using System.Text;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private string EntityRoot => Path.Combine(Project.RootPath, "Entities");

    private IEnumerable<string> EntityJsonFiles() => ProjectCatalog.Read(Project).Descendants()
        .Where(node => node.Kind == ProjectResourceKind.Json).Select(node => node.Path);

    public IReadOnlyList<string> EntityPackageFiles() => ProjectCatalog.Read(Project).Descendants()
        .Where(node => node.IsXysPackage).Select(node => node.Path)
        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();

    public bool IsEntityPackageFile(string path)
    {
        if (!Inside(Project.RootPath, path) || ProjectResourceTypes.Classify(Path.GetFileName(path), false) != ProjectResourceKind.Json)
            return false;
        try
        {
            return ProjectFileNode.HasXysFormat(ResourcePath(path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    public string? DefaultEntityPackage()
    {
        var files = EntityPackageFiles();
        return files.FirstOrDefault(path => Path.GetRelativePath(EntityRoot, path).Equals("entities.json", StringComparison.OrdinalIgnoreCase))
            ?? (files.Count == 1 ? files[0] : null);
    }

    public XysPackage ReadEntityPackage(string path)
    {
        string file = ResourcePath(path);
        RequireEntityPackage(file);
        return XysPackage.Load(file);
    }

    public string CreateEntityPackage(string name, XysEditDocument document)
    {
        name = name.Trim();
        if (name.Length == 0 || name.Equals(".json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请输入资源包名称。", nameof(name));
        string folder = EnsureStarterFolder(Project.RootPath, "Entities");
        if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) name += ".json";
        string target = Destination(folder, name);
        RequireVacant(target);
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(document.Source)), true);
        return target;
    }

    public Guid OpenEntityPackage(string path, XysEditDocument document)
    {
        string file = ResourcePath(path);
        RequireEntityPackage(file);
        Guid id = Register(file);
        document.Open(File.ReadAllText(file));
        return id;
    }

    public string UpdateEntityPackage(Guid id, XysEditDocument document)
    {
        var matches = EntityJsonFiles().Where(path => ReadRegistered(path) == id).Take(2).ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("实体资源已删除、移出项目 或身份重复，请另存为。");
        string path = ResourcePath(matches[0]);
        document.Save(path);
        return path;
    }

    private void RequireEntityPackage(string path)
    {
        if (ProjectResourceTypes.Classify(Path.GetFileName(path), false) != ProjectResourceKind.Json)
            throw new ArgumentException("请选择当前项目内的 JSON 资源。");
    }
}