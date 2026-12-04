namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    internal void EnsureGraphicsRoots()
    {
        string root = EnsureStarterFolder(Project.RootPath, "Graphics");
        EnsureStarterFolder(root, "Elements"); EnsureStarterFolder(root, "Composites");
    }

    internal void CreateVectorFile(string path, MemoryStream data)
    {
        string target = Destination(Path.GetDirectoryName(path)!, Path.GetFileName(path));
        RequireVacant(target);
        WriteFile(target, data.WriteTo, true);
    }

    internal void UpdateVectorFile(string path, MemoryStream data)
    {
        string file = ResourcePath(path);
        File.WriteAllBytes(file, data.ToArray());
    }
}