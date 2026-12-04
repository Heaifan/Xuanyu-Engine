using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02C02SearchExchange
{
    [Fact]
    public void ImportAndExportKeepContentsWithoutDuplicatingExistingIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(Path.Combine(temp.Root, "P"), "测试"); var resources = context.Resources!;
        string external = Path.Combine(temp.Root, "External"); Directory.CreateDirectory(external);
        string original = Path.Combine(external, "data.json"); File.WriteAllText(original, "{\"v\":1}");
        var id = Guid.NewGuid(); File.WriteAllText(original + ".asset-id", id.ToString("D"));
        string imported = resources.ImportFile(original, project.RootPath);
        Assert.NotNull(resources.ReadIdentity(imported)); Assert.NotEqual(id, resources.ReadIdentity(imported));
        Assert.Equal(File.ReadAllText(original), File.ReadAllText(imported));
        Assert.Equal(id.ToString("D"), File.ReadAllText(original + ".asset-id"));
        string importedDirectory = resources.ImportDirectory(external, project.RootPath);
        string nested = Path.Combine(importedDirectory, "data.json");
        Assert.NotEqual(resources.ReadIdentity(imported), resources.ReadIdentity(nested));
        string output = Path.Combine(temp.Root, "Export"); Directory.CreateDirectory(output);
        string exported = resources.Export(imported, output);
        Assert.Equal(File.ReadAllText(original), File.ReadAllText(exported));
        Assert.False(File.Exists(exported + ".asset-id"));
        string exportedDirectory = resources.Export(importedDirectory, output);
        Assert.Equal(File.ReadAllText(original), File.ReadAllText(Path.Combine(exportedDirectory, "data.json")));
        Assert.Empty(Directory.GetFiles(exportedDirectory, "*.asset-id", SearchOption.AllDirectories));
        Assert.Throws<IOException>(() => resources.Export(imported, output));
        Assert.Throws<ArgumentException>(() => resources.Export(imported, project.RootPath));
        Assert.Throws<ArgumentException>(() => resources.ImportFile(original + ".asset-id", project.RootPath));
    }

    [Fact]
    public void RecursiveSearchIgnoresCaseSupportsScopeAndTypeAndHidesIdentities()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string graphics = resources.CreateDirectory(project.RootPath, "Graphics");
        string elements = resources.CreateDirectory(graphics, "Elements");
        string circle = resources.CreateFile(elements, "Circle.svg");
        string other = resources.CreateDirectory(project.RootPath, "Other");
        resources.CreateFile(other, "circle.json"); resources.CreateFile(elements, "Rectangle.svg");
        var root = resources.RefreshCatalog(); var dir = root.Children.Single(n => n.Path == graphics);
        foreach (string query in new[] { "circle", "Circle", "CIRCLE", " circle " })
        {
            Assert.Equal(2, ProjectResourceSearch.Browse(root, root, query, true).Count);
            Assert.Equal(circle, Assert.Single(ProjectResourceSearch.Browse(root, dir, query, false)).Path);
            Assert.Equal(circle, Assert.Single(ProjectResourceSearch.Browse(root, root, query, true, ProjectResourceKind.Vector)).Path);
        }
        Assert.Equal(2, ProjectResourceSearch.Browse(root, root, "", true, ProjectResourceKind.Vector).Count);
        Assert.Empty(ProjectResourceSearch.Browse(root, root, ".asset-id", true));
        Assert.Equal(dir.Children.ToArray(), ProjectResourceSearch.Browse(root, dir, "", true, includeSubdirectories: false).ToArray());
        Assert.Equal(project.RootPath, root.Path);
    }

    [Fact]
    public void BrowseIncludesNestedFilesByDefaultAndKeepsDirectoriesNavigable()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string models = resources.CreateDirectory(project.RootPath, "Models");
        string sub = resources.CreateDirectory(models, "Test");
        string deep = resources.CreateDirectory(sub, "Deep");
        string direct = resources.CreateFile(models, "Top.json");
        string nested = resources.CreateFile(deep, "Probe.json");
        string other = resources.CreateFile(project.RootPath, "Outside.json");
        var root = resources.RefreshCatalog(); var dir = root.Children.Single(n => n.Path == models);
        var all = ProjectResourceSearch.Browse(root, dir, "", true);
        Assert.Equal(new[] { sub, nested, direct }, all.Select(n => n.Path).ToArray());
        Assert.DoesNotContain(all, n => n.Path == deep || n.Path == other ||
            n.Kind == ProjectResourceKind.IdentityMetadata);
        Assert.Equal(new[] { sub, direct }, ProjectResourceSearch.Browse(root, dir, "", false,
            includeSubdirectories: false).Select(n => n.Path).ToArray());
        Assert.Equal(nested, Assert.Single(ProjectResourceSearch.Browse(root, dir, "PROBE", false,
            includeSubdirectories: false)).Path);
        Assert.Equal(other, Assert.Single(ProjectResourceSearch.Browse(root, dir, "OUTSIDE", true,
            includeSubdirectories: false)).Path);
        Assert.Equal(2, ProjectResourceSearch.Browse(root, dir, "", false,
            ProjectResourceKind.Json, includeSubdirectories: false).Count);
    }
}