namespace XuanYu.Editor.Xya;

public static class ProjectResourceSearch
{
    public static IReadOnlyList<ProjectFileNode> Browse(ProjectFileNode root, ProjectFileNode directory,
        string query, bool wholeProject, ProjectResourceKind? kind = null, bool includeSubdirectories = true)
    {
        query = query.Trim();
        if (query.Length == 0 && kind is null)
        {
            if (!includeSubdirectories) return directory.Children;
            return directory.Children.Where(node => node.IsDirectory)
                .Concat(directory.Descendants().Where(node => !node.IsDirectory &&
                    node.Kind != ProjectResourceKind.IdentityMetadata)).ToArray();
        }
        var scope = wholeProject ? root : directory;
        return scope.Descendants().Where(node =>
            node.Kind != ProjectResourceKind.IdentityMetadata &&
            (kind is null || node.Kind == kind) &&
            node.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
    }
}