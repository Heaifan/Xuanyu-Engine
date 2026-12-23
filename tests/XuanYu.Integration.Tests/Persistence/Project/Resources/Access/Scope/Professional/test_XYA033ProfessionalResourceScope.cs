using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA033ProfessionalResourceScope
{
    private static readonly string Root = Path.GetFullPath("ScopeTest");

    [Theory]
    [InlineData(ProjectResourceScope.Xys, "unit.xys", "legacy.json")]
    [InlineData(ProjectResourceScope.Xyv, "icon.svg", "photo.png")]
    [InlineData(ProjectResourceScope.Xyl, "object.xyobj", "model.xymdl")]
    [InlineData(ProjectResourceScope.Xyr, "supply.xyrwf", "event.xyrwf")]
    public void SelectsAssetsInFreeDirectories(ProjectResourceScope scope, string first, string second)
    {
        var mixed = Directory("Supply", null, File("Supply/unit.xys"), File("Supply/legacy.json", true),
            File("Supply/icon.svg"), File("Supply/photo.png"), File("Supply/object.xyobj"),
            File("Supply/model.xymdl"), File("Supply/supply.xyrwf"), File("Supply/event.xyrwf"),
            File("Supply/notes.json"));
        var root = Directory("", null, mixed, Directory("Empty", null));
        var visible = ProjectWorkspaceScope.VisiblePaths(root, scope);
        Assert.True(visible.SetEquals([root.Path, mixed.Path, At("Supply/" + first), At("Supply/" + second)]));
    }

    [Fact]
    public void InheritsBindingAndRetainsMixedAssetAncestors()
    {
        var inherited = Directory("Supply/Empty", null);
        var overrideEmpty = Directory("Supply/Graphics", FolderSystem.Xyv);
        var cross = Directory("Supply/Workflow", FolderSystem.Xyr, File("Supply/Workflow/icon.svg"));
        var supply = Directory("Supply", FolderSystem.Xys, inherited, overrideEmpty, cross,
            File("Supply/notes.json"));
        var root = Directory("", null, supply);
        var xys = ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.Xys);
        Assert.True(xys.SetEquals([root.Path, supply.Path, inherited.Path]));
        var xyv = ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.Xyv);
        Assert.True(xyv.SetEquals([root.Path, supply.Path, overrideEmpty.Path, cross.Path,
            At("Supply/Workflow/icon.svg")]));
        var xyr = ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.Xyr);
        Assert.True(xyr.SetEquals([root.Path, supply.Path, cross.Path]));
    }

    [Fact]
    public void SearchKeepsScopeAndAncestors()
    {
        var branch = Directory("Supply", null, Directory("Supply/Deep", null,
            File("Supply/Deep/target.xyrwf"), File("Supply/Deep/target.svg"), File("Supply/Deep/other.xyrwf")));
        var root = Directory("", null, branch);
        var visible = ProjectResourceSearch.VisiblePaths(root, ProjectResourceScope.Xyr, " TARGET ");
        Assert.True(visible.SetEquals([root.Path, branch.Path, At("Supply/Deep"), At("Supply/Deep/target.xyrwf")]));
    }

    [Fact]
    public void LegacyScopesKeepTheirExistingVisibility()
    {
        var plain = Directory("Empty", null);
        var simulation = Directory("Simulation", null, Directory("Simulation/Mechanisms", null));
        var root = Directory("", null, plain, simulation, File("icon.svg"), File("notes.json"));
        var all = ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.All);
        Assert.Equal(root.Descendants().Count() + 1, all.Count);
        var workflow = ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.Workflow);
        Assert.True(workflow.SetEquals([root.Path, simulation.Path, At("Simulation/Mechanisms")]));
        var graphics = ProjectWorkspaceScope.VisiblePaths(root, ProjectResourceScope.Graphics);
        Assert.True(graphics.SetEquals([root.Path, plain.Path, At("icon.svg")]));
    }

    private static string At(string relative) => Path.GetFullPath(Path.Combine(Root, relative));

    private static ProjectFileNode Directory(string relative, FolderSystem? binding, params ProjectFileNode[] children) =>
        new(At(relative), Path.GetFileName(At(relative)), true, 0, children) { ExplicitFolderBinding = binding };

    private static ProjectFileNode File(string relative, bool legacyXys = false) =>
        new(At(relative), Path.GetFileName(relative), false, 0, []) { IsXysPackage = legacyXys };
}