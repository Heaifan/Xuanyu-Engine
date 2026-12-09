using XuanYu.Editor.Pages;

namespace XuanYu.Editor.Xya;

public enum ProjectResourceScope { All, World, Terrain, Simulation, Graphics, Entities }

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
        foreach (var child in root.Children) Include(child, scope, Branch(child.Name), result);
        return result;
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
        else if (!included)
            included = scope switch
            {
                ProjectResourceScope.World => node.Kind == ProjectResourceKind.Scene,
                ProjectResourceScope.Terrain => node.Kind == ProjectResourceKind.Elevation,
                ProjectResourceScope.Graphics => node.Kind == ProjectResourceKind.Vector,
                ProjectResourceScope.Simulation => node.Kind is ProjectResourceKind.XylObject or ProjectResourceKind.XylExperiment || ProjectResourceTypes.IsXylModel(node.Kind),
                _ => false
            };
        if (included) paths.Add(node.Path);
        return included;
    }
}