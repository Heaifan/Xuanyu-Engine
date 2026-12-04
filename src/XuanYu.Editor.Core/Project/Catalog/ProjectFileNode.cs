namespace XuanYu.Editor.Xya;

public sealed record ProjectFileNode(string Path, string Name, bool IsDirectory,
    long Bytes, IReadOnlyList<ProjectFileNode> Children)
{
    public ProjectResourceKind Kind => ProjectResourceTypes.Classify(Name, IsDirectory);
    public int FileCount => IsDirectory ? Children.Sum(node => node.FileCount) : 1;
    public int DirectoryCount => IsDirectory ? 1 + Children.Sum(node => node.DirectoryCount) : 0;
    public IEnumerable<ProjectFileNode> Descendants()
    {
        foreach (var child in Children)
        {
            yield return child;
            foreach (var nested in child.Descendants()) yield return nested;
        }
    }
}