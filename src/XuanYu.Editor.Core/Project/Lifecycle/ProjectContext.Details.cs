using System.Text.Json;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    private static XyaProject InitializeDefaultFolderBindings(XyaProject project)
    {
        if (project.Manifest.DefaultFolderBindingsInitialized) return project;
        new ProjectResources(project).InitializeDefaultFolderBindings();
        var updated = project with { Manifest = project.Manifest with { DefaultFolderBindingsInitialized = true } };
        WriteManifest(updated);
        return updated;
    }

    public XyaProject ReadClosedProject(string directory)
    {
        RequireClosed();
        string root = Path.GetFullPath(directory);
        return new XyaProject(root, ReadManifest(ProjectFileFormats.ManifestPath(root)));
    }

    public XyaProject EditClosedProject(string directory, string name, string description)
    {
        var project = ReadClosedProject(directory);
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException("项目名称不能为空。", nameof(name));
        var manifest = project.Manifest with { Name = name, Description = description.Trim() };
        File.WriteAllText(project.ManifestPath, JsonSerializer.Serialize(manifest, Options));
        return project with { Manifest = manifest };
    }

    public void DeleteClosedProject(string directory)
    {
        var project = ReadClosedProject(directory);
        if ((File.GetAttributes(project.RootPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("不能删除链接指向的项目目录。");
        Directory.Delete(project.RootPath, recursive: true);
    }
}