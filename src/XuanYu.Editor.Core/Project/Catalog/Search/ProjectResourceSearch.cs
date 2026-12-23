namespace XuanYu.Editor.Xya;

public static class ProjectResourceSearch
{
    public static HashSet<string> ScenePaths(ProjectFileNode root, string query = "")
    {
        query = query.Trim();
        var paths = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        paths.Add(root.Path);
        foreach (var scene in root.Descendants())
        {
            if (scene.Kind != ProjectResourceKind.Scene || !scene.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            string? path = scene.Path;
            while (path is not null && paths.Add(path)) path = Path.GetDirectoryName(path);
        }
        return paths;
    }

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

    public static HashSet<string> VisiblePaths(ProjectFileNode root, ProjectResourceScope scope, string query)
    {
        var scoped = ProjectWorkspaceScope.VisiblePaths(root, scope);
        if (scope is ProjectResourceScope.Workflow or ProjectResourceScope.Graphics)
            scoped.UnionWith(ProjectWorkspaceScope.VisiblePaths(root,
                scope == ProjectResourceScope.Workflow ? ProjectResourceScope.Xyr : ProjectResourceScope.Xyv));
        query = query.Trim();
        if (query.Length == 0) return scoped;
        var result = new HashSet<string>(scoped.Comparer) { root.Path };
        foreach (var node in root.Descendants())
        {
            if (!scoped.Contains(node.Path) || !node.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            result.Add(node.Path);
            for (var parent = Path.GetDirectoryName(node.Path); parent is not null && scoped.Contains(parent);
                parent = Path.GetDirectoryName(parent)) result.Add(parent);
        }
        return result;
    }
}
