namespace XuanYu.Editor.Xya;

internal static class ProjectProfessionalResourceScope
{
    internal static bool TryInclude(ProjectFileNode root, ProjectResourceScope scope, HashSet<string> paths)
    {
        FolderSystem? system = scope switch
        {
            ProjectResourceScope.Xys => FolderSystem.Xys,
            ProjectResourceScope.Xyv => FolderSystem.Xyv,
            ProjectResourceScope.Xyl => FolderSystem.Xyl,
            ProjectResourceScope.Xyr => FolderSystem.Xyr,
            _ => null
        };
        if (system is not FolderSystem selected) return false;
        foreach (var child in root.Children) Include(child, selected, null, paths);
        return true;
    }

    private static bool Include(ProjectFileNode node, FolderSystem system, FolderSystem? inherited, HashSet<string> paths)
    {
        bool included;
        if (node.IsDirectory)
        {
            FolderSystem? binding = node.ExplicitFolderBinding ?? inherited;
            included = binding == system;
            foreach (var child in node.Children)
                if (Include(child, system, binding, paths)) included = true;
        }
        else included = Matches(node, system);
        if (included) paths.Add(node.Path);
        return included;
    }

    private static bool Matches(ProjectFileNode node, FolderSystem system) => system switch
    {
        FolderSystem.Xys => node.Kind == ProjectResourceKind.XysAsset || node.IsXysPackage,
        FolderSystem.Xyv => node.Kind is ProjectResourceKind.Vector or ProjectResourceKind.Image,
        FolderSystem.Xyl => node.Kind is ProjectResourceKind.XylObject or ProjectResourceKind.XylExperiment ||
            ProjectResourceTypes.IsXylModel(node.Kind),
        FolderSystem.Xyr => node.Kind == ProjectResourceKind.XyrWorkflow,
        _ => false
    };
}