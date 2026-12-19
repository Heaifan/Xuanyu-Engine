using System.Text.Json;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    public const string ManifestFileName = "project.xyprj";
    private const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public XyaProject? Current { get; private set; }
    public ProjectResources? Resources { get; private set; }
    public event Action? Changed;

    public XyaProject Create(string directory, string name, Action<ProjectResources>? initialize = null)
    {
        RequireClosed();
        string root = Path.GetFullPath(directory);
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException("项目名称不能为空。", nameof(name));
        if (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any())
            throw new IOException("请使用空目录创建项目。");

        var project = new XyaProject(root, new ProjectManifest(CurrentVersion, Guid.NewGuid(), name)
        { DefaultFolderBindingsInitialized = initialize is null });
        Directory.CreateDirectory(root);
        using (var file = new FileStream(project.ManifestPath, FileMode.CreateNew, FileAccess.Write))
            JsonSerializer.Serialize(file, project.Manifest, Options);
        initialize?.Invoke(new ProjectResources(project));
        return Activate(initialize is null ? project : InitializeDefaultFolderBindings(project));
    }

    public XyaProject Open(string directory)
    {
        RequireClosed();
        string root = Path.GetFullPath(directory);
        string path = ProjectFileFormats.ManifestPath(root);
        var manifest = ReadManifest(path);
        return Activate(InitializeDefaultFolderBindings(new XyaProject(root, manifest)));
    }

    public void Close()
    {
        if (Current is null) return;
        Current = null;
        Resources = null;
        Changed?.Invoke();
    }

    private XyaProject Activate(XyaProject project)
    {
        var resources = new ProjectResources(project);
        resources.RefreshCatalog();
        Current = project;
        Resources = resources;
        Changed?.Invoke();
        return project;
    }

    private void RequireClosed()
    {
        if (Current is not null)
            throw new InvalidOperationException("请先关闭当前项目。");
    }

    private static ProjectManifest ReadManifest(string path)
    {
        using var file = File.OpenRead(path);
        ProjectManifest? manifest;
        try { manifest = JsonSerializer.Deserialize<ProjectManifest>(file, Options); }
        catch (JsonException error)
        {
            throw new InvalidDataException("项目清单 JSON 格式错误。", error);
        }
        if (manifest is null || manifest.Version != CurrentVersion ||
            manifest.Id == Guid.Empty || string.IsNullOrWhiteSpace(manifest.Name))
            throw new InvalidDataException("项目清单版本或身份信息无效。");
        return manifest;
    }
}