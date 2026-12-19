using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D01R01Scope
{
    [Fact]
    public void ScopedViewsUseRealPathsAndKeepCompleteCatalog()
    {
        using var directory = new TestAssetProject();
        var context = new ProjectContext(); context.Create(directory.Root, "Scope");
        var resources = context.Resources!;
        string graphics = resources.CreateDirectory(directory.Root, "Graphics");
        string elements = resources.CreateDirectory(graphics, "Elements");
        string svg = resources.CreateFile(elements, "Probe.svg");
        string world = resources.CreateDirectory(directory.Root, "World");
        string entities = resources.CreateDirectory(directory.Root, "Entities");
        string xys = resources.CreateEntityPackage("Unit", new XysEditDocument());
        string ordinary = resources.CreateFile(entities, "Ordinary.json");
        string simulation = resources.CreateDirectory(directory.Root, "Simulation");
        string terrain = resources.CreateDirectory(directory.Root, "Terrain");
        string custom = resources.CreateDirectory(directory.Root, "Custom");
        string externalSvg = resources.CreateFile(custom, "Other.svg");
        string moved = resources.Move(resources.CreateEntityPackage("Supply", new XysEditDocument()), custom);
        string externalJson = resources.CreateFile(custom, "Other.json");
        File.WriteAllText(resources.CreateFile(custom, "Broken.json"), "{");
        Guid id = resources.ReadIdentity(svg)!.Value;
        var snapshot = resources.RefreshCatalog();
        var vector = ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectWorkspaceScope.ForPage(PageId.Tools));
        Assert.Contains(svg, vector); Assert.Contains(elements, vector); Assert.Contains(externalSvg, vector);
        Assert.DoesNotContain(xys, vector); Assert.DoesNotContain(simulation, vector);
        var entity = ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectWorkspaceScope.ForPage(PageId.Tools, true));
        Assert.Contains(xys, entity); Assert.DoesNotContain(svg, entity);
        Assert.Contains(moved, entity); Assert.Contains(custom, entity);
        Assert.DoesNotContain(ordinary, entity); Assert.DoesNotContain(externalJson, entity);
        Assert.DoesNotContain(Path.Combine(custom, "Broken.json"), entity);
        var found = ProjectResourceSearch.VisiblePaths(snapshot, ProjectResourceScope.Entities, "Supply");
        Assert.Contains(moved, found); Assert.Contains(custom, found); Assert.DoesNotContain(xys, found);
        var worldView = ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectWorkspaceScope.ForPage(PageId.World));
        Assert.Contains(moved, worldView); Assert.DoesNotContain(externalJson, worldView);
        Assert.Contains(world, worldView); Assert.Contains(xys, worldView); Assert.DoesNotContain(svg, worldView);
        Assert.Contains(terrain, ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectResourceScope.Terrain));
        Assert.Contains(simulation, ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectResourceScope.Simulation));
        var all = ProjectWorkspaceScope.VisiblePaths(snapshot, ProjectResourceScope.All);
        Assert.Equal(snapshot.Descendants().Count() + 1, all.Count);
        Assert.Equal(id, resources.ReadIdentity(svg));
        Assert.Same(resources, context.Resources);
    }
}