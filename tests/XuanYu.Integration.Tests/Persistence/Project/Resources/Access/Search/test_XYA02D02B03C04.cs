using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02B03C04
{
    [Fact]
    public void SearchKeepsAncestorsAndRespectsWorkspaceScope()
    {
        string path = Path.Combine(Path.GetTempPath(), "xye-search");
        ProjectFileNode FileNode(string folder, string name) => new(Path.Combine(path, folder, name), name, false, 0, []);
        var vector = FileNode("Graphics", "unit.svg");
        var other = FileNode("Graphics", "flag.svg");
        var entity = FileNode("Entities", "unit.json");
        var graphics = new ProjectFileNode(Path.Combine(path, "Graphics"), "Graphics", true, 0, [vector, other]);
        var entities = new ProjectFileNode(Path.Combine(path, "Entities"), "Entities", true, 0, [entity]);
        var root = new ProjectFileNode(path, "project", true, 0, [graphics, entities]);
        var found = ProjectResourceSearch.VisiblePaths(root, ProjectResourceScope.Graphics, " UNIT ");
        Assert.Contains(root.Path, found); Assert.Contains(graphics.Path, found); Assert.Contains(vector.Path, found);
        Assert.DoesNotContain(other.Path, found); Assert.DoesNotContain(entity.Path, found);
        Assert.DoesNotContain(entities.Path, found);
        Assert.Single(ProjectResourceSearch.VisiblePaths(root, ProjectResourceScope.Graphics, "missing"));
        Assert.True(ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.Graphics)
            .SetEquals(ProjectResourceSearch.VisiblePaths(root, ProjectResourceScope.Graphics, "")));
    }
}