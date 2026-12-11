using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02R01C03B01F01AF01
{
    [Fact]
    public void WorkflowScopeKeepsMechanismsAndTheirFoldersWithoutExperimentReports()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string path = resources.CreateXyrWorkflow("移动", []);
        string mechanisms = Path.GetDirectoryName(path)!;
        string simulation = Path.GetDirectoryName(mechanisms)!;
        string empty = resources.CreateDirectory(mechanisms, "运动");
        string reports = resources.CreateDirectory(simulation, "Reports");
        string report = resources.CreateFile(reports, "report.json");
        string elsewhere = resources.CreateDirectory(temp.Root, "Other");
        string moved = resources.Move(path, elsewhere, "转向");
        var snapshot = resources.RefreshCatalog();
        var visible = ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectResourceScope.Workflow);
        Assert.Contains(simulation, visible); Assert.Contains(mechanisms, visible); Assert.Contains(empty, visible);
        Assert.Contains(moved, visible); Assert.Contains(elsewhere, visible);
        Assert.DoesNotContain(reports, visible); Assert.DoesNotContain(report, visible);
        Assert.Contains(report, ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectResourceScope.Simulation));
        Assert.Contains(report, ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectResourceScope.All));
        var found = ProjectResourceSearch.VisiblePaths(snapshot, ProjectResourceScope.Workflow, "转向");
        Assert.Contains(moved, found); Assert.Contains(elsewhere, found); Assert.DoesNotContain(empty, found);
    }
}