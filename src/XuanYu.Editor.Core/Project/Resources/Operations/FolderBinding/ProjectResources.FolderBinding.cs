namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public FolderSystem? ReadFolderBinding(string path) => FolderBindingFile.Read(BindingDirectory(path));

    public void SetFolderBinding(string path, FolderSystem? system) =>
        FolderBindingFile.Write(BindingDirectory(path), system);

    public FolderSystem? ResolveFolderBinding(string path)
    {
        string directory = BindingDirectory(path);
        while (Path.GetRelativePath(Project.RootPath, directory) != ".")
        {
            if (FolderBindingFile.Read(directory) is FolderSystem system) return system;
            directory = Path.GetDirectoryName(directory)!;
        }
        return null;
    }

    private string BindingDirectory(string path)
    {
        string directory = ProjectResourcePaths.Existing(Project.RootPath, path, true);
        if (Path.GetRelativePath(Project.RootPath, directory) == ".")
            throw new ArgumentException("项目根目录不支持绑定。", nameof(path));
        return directory;
    }
}
