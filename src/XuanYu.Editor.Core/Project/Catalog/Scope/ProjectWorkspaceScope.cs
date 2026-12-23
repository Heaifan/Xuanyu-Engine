using XuanYu.Editor.Pages;

namespace XuanYu.Editor.Xya;

public enum ProjectResourceScope { All, World, Terrain, Simulation, Graphics, Entities, Workflow, Xys, Xyv, Xyl, Xyr }

public static class ProjectWorkspaceScope
{
    public static ProjectResourceScope ForPage(PageId page, bool entityTool = false) => page switch
    {
        PageId.World => ProjectResourceScope.World,
        PageId.Terrain => ProjectResourceScope.Terrain,
        PageId.Simulation => ProjectResourceScope.Simulation,
        PageId.Tools => entityTool ? ProjectResourceScope.Entities : ProjectResourceScope.Graphics,
        _ => ProjectResourceScope.All
    };

    public static HashSet<string> VisiblePaths(ProjectFileNode root, ProjectResourceScope scope)
    {
        var result = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        result.Add(root.Path);
        if (ProjectProfessionalResourceScope.TryInclude(root, scope, result)) return result;
        if (scope == ProjectResourceScope.Workflow)
        {
            foreach (var child in root.Children) IncludeWorkflow(child, false, true, result);
            return result;
        }
        foreach (var child in root.Children) Include(child, scope, Branch(child.Name), result);
        return result;
    }

    private static bool IncludeWorkflow(ProjectFileNode node, bool mechanismFolder, bool topLevel, HashSet<string> paths)
    {
        bool simulation = topLevel && node.IsDirectory && node.Name.Equals("Simulation", StringComparison.OrdinalIgnoreCase);
        mechanismFolder |= node.IsDirectory && node.Name.Equals("Mechanisms", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(Path.GetFileName(Path.GetDirectoryName(node.Path)), "Simulation", StringComparison.OrdinalIgnoreCase);
        bool included = node.IsDirectory ? mechanismFolder || simulation : node.Kind == ProjectResourceKind.XyrWorkflow;
        foreach (var child in node.Children)
            if (IncludeWorkflow(child, mechanismFolder, false, paths)) included = true;
        if (included) paths.Add(node.Path);
        return included;
    }

    private static ProjectResourceScope Branch(string name) => name.ToLowerInvariant() switch
    {
        "world" => ProjectResourceScope.World,
        "terrain" => ProjectResourceScope.Terrain,
        "simulation" => ProjectResourceScope.Simulation,
        "graphics" => ProjectResourceScope.Graphics,
        "entities" => ProjectResourceScope.Entities,
        _ => ProjectResourceScope.All
    };

    private static bool Include(ProjectFileNode node, ProjectResourceScope scope, ProjectResourceScope branch, HashSet<string> paths)
    {
        bool included = scope == ProjectResourceScope.All || branch == scope ||
            (scope == ProjectResourceScope.World && branch == ProjectResourceScope.Entities);
        if (node.IsDirectory)
        {
            foreach (var child in node.Children)
                if (Include(child, scope, branch, paths)) included = true;
            if (branch == ProjectResourceScope.All && node.Children.Count == 0) included = true;
        }
        else if (scope == ProjectResourceScope.Entities)
            included = node.IsXysPackage || node.Kind == ProjectResourceKind.XysAsset;
        else if (!included)
            included = scope switch
            {
                ProjectResourceScope.World => node.Kind is ProjectResourceKind.Scene or ProjectResourceKind.XysAsset || node.IsXysPackage,
                ProjectResourceScope.Terrain => node.Kind == ProjectResourceKind.Elevation,
                ProjectResourceScope.Graphics => node.Kind == ProjectResourceKind.Vector,
                ProjectResourceScope.Simulation => node.Kind is ProjectResourceKind.XylObject or ProjectResourceKind.XylExperiment or ProjectResourceKind.XyrWorkflow || ProjectResourceTypes.IsXylModel(node.Kind),
                _ => false
            };
        if (included) paths.Add(node.Path);
        return included;
    }
}