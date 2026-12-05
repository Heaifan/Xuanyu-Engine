using System.Xml.Linq;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources(XyaProject project)
{
    public XyaProject Project { get; private set; } = project;
    internal void UpdateProjectManifest(XyaProject updated) => Project = updated;
    private VectorAssetLibrary? _graphics;
    public VectorAssetLibrary Graphics => _graphics ??= new(Path.Combine(Project.RootPath, "Graphics"), this);
    public IReadOnlyList<string> IdentityIssues { get; private set; } = [];

    public XElement ReadVectorPreview(string path)
    {
        string file = ResourcePath(path);
        if (ProjectResourceTypes.Classify(Path.GetFileName(file), false) != ProjectResourceKind.Vector)
            throw new ArgumentException("预览需要 SVG 资源。", nameof(path));
        if (!Graphics.Contains(file)) return XElement.Load(file);
        using var input = Graphics.OpenResolved(file, baseFrame: true);
        return XElement.Load(input);
    }

    public ProjectFileNode RefreshCatalog()
    {
        var root = ProjectCatalog.Read(Project);
        var identities = new Dictionary<Guid, string>();
        var issues = new List<string>();
        bool created = false;
        foreach (var node in root.Descendants().Where(n => ProjectResourceTypes.CanRegister(n.Kind)))
        {
            try
            {
                var id = ReadRegistered(node.Path);
                if (id is null)
                {
                    id = AssetIdentityFile.Create(node.Path);
                    created = true;
                }
                string path = Path.GetRelativePath(Project.RootPath, node.Path);
                if (!identities.TryAdd(id.Value, path))
                    issues.Add($"重复资源 GUID {id.Value:D}：{identities[id.Value]} / {path}");
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
            { issues.Add($"{Path.GetRelativePath(Project.RootPath, node.Path)}：{error.Message}"); }
        }
        IdentityIssues = issues.AsReadOnly();
        root = created ? ProjectCatalog.Read(Project) : root;
        ReferenceReport = BuildReferenceReport(root);
        return root;
    }

    public string CreateDirectory(string parent, string name)
    {
        string path = Path.Combine(ProjectResourcePaths.Existing(Project.RootPath, parent, true),
            ProjectResourcePaths.FolderName(name));
        if (File.Exists(path) || Directory.Exists(path)) throw new IOException("同名文件或目录已存在。");
        Directory.CreateDirectory(path);
        return path;
    }

    public Guid? ReadIdentity(string path) => ReadRegistered(ResourcePath(path));

    public Guid Register(string path)
    {
        string file = ResourcePath(path);
        return ReadRegistered(file) ?? AssetIdentityFile.Create(file);
    }

    private static Guid? ReadRegistered(string file)
    {
        string meta = AssetIdentityFile.Sidecar(file);
        if (!File.Exists(meta)) return null;
        if ((File.GetAttributes(meta) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("身份文件不支持文件系统链接入口。");
        return AssetIdentityFile.Read(meta);
    }

    private string ResourcePath(string path)
    {
        string file = ProjectResourcePaths.Existing(Project.RootPath, path, false);
        if (!ProjectResourceTypes.CanRegister(ProjectResourceTypes.Classify(Path.GetFileName(file), false)))
            throw new ArgumentException("项目清单与身份元数据不能登记为普通资源。", nameof(path));
        return file;
    }
}