using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02B03C04
{
    [Fact]
    public void SceneTreeKeepsBothSameNamedScenesAndOnlyTheirAncestors()
    {
        string path = Path.GetFullPath("SceneProject");
        ProjectFileNode FileNode(string folder, string name) => new(Path.Combine(path, folder, name), name, false, 0, []);
        var first = FileNode("World", "base.xyscn");
        var second = FileNode("Supply", "base.xyscn");
        var old = FileNode("Supply", "legacy.xyscene");
        var world = new ProjectFileNode(Path.Combine(path, "World"), "World", true, 0, [first, FileNode("World", "icon.svg")]);
        var supply = new ProjectFileNode(Path.Combine(path, "Supply"), "Supply", true, 0, [second, old]);
        var root = new ProjectFileNode(path, "Project", true, 0, [world, supply, FileNode("", "base.xys")]);
        Assert.True(ProjectResourceSearch.ScenePaths(root).SetEquals(
            [path, world.Path, supply.Path, first.Path, second.Path, old.Path]));
        Assert.Equal(path, Assert.Single(ProjectResourceSearch.ScenePaths(root with { Children = [] })));
        Assert.Equal(path, Assert.Single(ProjectResourceSearch.ScenePaths(root, "icon")));
        Assert.True(ProjectResourceSearch.ScenePaths(root, " LEGACY ").SetEquals([path, supply.Path, old.Path]));
    }

    [Theory]
    [InlineData(ProjectResourceScope.Workflow, FolderSystem.Xyr)]
    [InlineData(ProjectResourceScope.Graphics, FolderSystem.Xyv)]
    public void ProfessionalBrowserKeepsBoundBusinessFoldersWithNoAssets(ProjectResourceScope scope, FolderSystem binding)
    {
        string path = Path.GetFullPath("Project");
        string group = Path.Combine(path, "业务");
        var helper = new ProjectFileNode(Path.Combine(group, "补给"), "补给", true, 0, []);
        var folder = new ProjectFileNode(group, "业务", true, 0, [helper]) { ExplicitFolderBinding = binding };
        var root = new ProjectFileNode(path, "Project", true, 0, [folder]);
        Assert.True(ProjectResourceSearch.VisiblePaths(root, scope, "补给").SetEquals([path, group, helper.Path]));
        Assert.Single(ProjectResourceSearch.VisiblePaths(root, scope, "射击"));
    }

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
