namespace XuanYu.Editor.Xya;

public static class ProjectCatalog
{
    public static ProjectFileNode Read(XyaProject project) =>
        ReadDirectory(new DirectoryInfo(project.RootPath), project.Manifest.Name);

    private static ProjectFileNode ReadDirectory(DirectoryInfo directory, string name)
    {
        var entries = directory.EnumerateFileSystemInfos()
            .Where(entry => (entry.Attributes & FileAttributes.ReparsePoint) == 0 &&
                !entry.Name.Equals(".git", StringComparison.OrdinalIgnoreCase))
            .OrderBy(entry => entry is FileInfo)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Name, StringComparer.Ordinal).ToArray();
        var children = new List<ProjectFileNode>();
        long metadataBytes = 0;
        foreach (var entry in entries)
        {
            if (entry is DirectoryInfo child) children.Add(ReadDirectory(child, child.Name));
            else if (entry.Name == FolderBindingFile.Name ||
                ProjectResourceTypes.Classify(entry.Name, false) == ProjectResourceKind.IdentityMetadata)
                metadataBytes += ((FileInfo)entry).Length;
            else children.Add(new ProjectFileNode(entry.FullName, entry.Name, false, ((FileInfo)entry).Length, [])
            {
                IsXysPackage = ProjectResourceTypes.Classify(entry.Name, false) == ProjectResourceKind.Json &&
                    ProjectFileNode.HasXysFormat(entry.FullName)
            });
        }
        return new ProjectFileNode(directory.FullName, name, true,
            metadataBytes + children.Sum(node => node.Bytes), children)
        { ExplicitFolderBinding = FolderBindingFile.Read(directory.FullName) };
    }
}
