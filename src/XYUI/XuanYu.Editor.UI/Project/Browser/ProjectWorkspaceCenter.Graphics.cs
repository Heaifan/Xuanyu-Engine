using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private int _motionIndex;

    private IReadOnlyList<ProjectFileNode> FilterGraphicMotion(IReadOnlyList<ProjectFileNode> rows)
    {
        if (_motionIndex == 0 || _wb.Project.Resources is not { } resources) return rows;
        var library = resources.Graphics;
        var candidates = rows.Where(node => !node.IsDirectory && node.Kind == ProjectResourceKind.Vector &&
            library.Contains(node.Path)).ToArray();
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var matches = library.FilterByMotion(candidates.Select(node => node.Path).ToArray(), _motionIndex == 2)
            .ToHashSet(comparer);
        return candidates.Where(node => matches.Contains(node.Path)).ToArray();
    }
}